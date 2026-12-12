// A URL pode ser configurada antes deste script, ex.:
// <script>window.FREELANCER_API_BASE_URL = 'http://localhost:5148/api';</script>
// Sem ela, usa a mesma origem da página (front servido pela própria API,
// local ou na demo). Abrindo o index.html direto do disco (file://), cai
// para o localhost padrão.
const API_BASE_URL = (window.FREELANCER_API_BASE_URL || (
    window.location.protocol === 'file:' || !window.location.origin || window.location.origin === 'null'
        ? 'http://localhost:5148/api'
        : `${window.location.origin}/api`
)).replace(/\/$/, '');

// Variáveis Globais
const clientForm = document.getElementById('client-form');
const contractForm = document.getElementById('contract-form');
const receiptForm = document.getElementById('receipt-form');
const messageDiv = document.getElementById('message');

const selectClient = document.getElementById('contractClientId');
const selectContract = document.getElementById('receiptContractId');

// ==========================================
// LÓGICA DE ABAS (TABS)
// ==========================================
const tabButtons = document.querySelectorAll('.tab-btn');
const tabContents = document.querySelectorAll('.tab-content');

tabButtons.forEach(btn => {
    btn.addEventListener('click', () => {
        tabButtons.forEach(b => b.classList.remove('active'));
        tabContents.forEach(c => c.style.display = 'none');

        btn.classList.add('active');
        const targetId = btn.getAttribute('data-target');
        const targetContent = document.getElementById(targetId);
        targetContent.style.display = 'contents';
    });
});

// ==========================================
// UTILITÁRIOS
// ==========================================
function showMessage(text, type) {
    messageDiv.textContent = text;
    messageDiv.className = `message ${type}`;
    messageDiv.classList.remove('hidden');
    setTimeout(() => messageDiv.classList.add('hidden'), 4000);
}

// Escapa valores vindos do usuário/servidor antes de interpolar em innerHTML.
function escapeHtml(value) {
    return String(value ?? '').replace(/[&<>"']/g, (c) => ({
        '&': '&amp;',
        '<': '&lt;',
        '>': '&gt;',
        '"': '&quot;',
        "'": '&#39;'
    }[c]));
}

async function readErrorMessage(res, fallback) {
    try {
        const errorData = await res.json();
        return errorData.error || errorData.message || fallback;
    } catch {
        return fallback;
    }
}

function formatCurrency(value) {
    return Number(value || 0).toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });
}

// O status agora vem da API como string: Active, Completed ou Cancelled.
function contractStatusLabel(status) {
    switch (status) {
        case 'Active':
            return '<span style="color:#16a34a; font-weight:bold;">Ativo</span>';
        case 'Completed':
            return '<span style="color:#2563eb; font-weight:bold;">Concluído</span>';
        case 'Cancelled':
            return '<span style="color:#dc2626; font-weight:bold;">Cancelado</span>';
        default:
            return escapeHtml(status);
    }
}


// ==========================================
// AUTENTICAÇÃO (JWT em sessionStorage)
// ==========================================
const TOKEN_KEY = 'freelancermanager_token';
const USER_NAME_KEY = 'freelancermanager_user_name';

const authPanel = document.getElementById('auth-panel');
const appTabs = document.getElementById('app-tabs');
const appWorkspace = document.getElementById('app-workspace');
const loginForm = document.getElementById('login-form');
const registerForm = document.getElementById('register-form');
const authMessageDiv = document.getElementById('auth-message');
const userPill = document.getElementById('user-pill');
const userNameSpan = document.getElementById('user-name');
const logoutBtn = document.getElementById('logout-btn');

function getToken() {
    return sessionStorage.getItem(TOKEN_KEY);
}

function saveSession(data) {
    sessionStorage.setItem(TOKEN_KEY, data.token);
    sessionStorage.setItem(USER_NAME_KEY, data.name || '');
}

function clearSession() {
    sessionStorage.removeItem(TOKEN_KEY);
    sessionStorage.removeItem(USER_NAME_KEY);
}

function showAuthMessage(text, type) {
    authMessageDiv.textContent = text;
    authMessageDiv.className = `message ${type}`;
    authMessageDiv.classList.remove('hidden');
}

function showAuth() {
    document.body.classList.add('auth-mode');
    authPanel.classList.remove('hidden');
    appTabs.classList.add('hidden');
    appWorkspace.classList.add('hidden');
    userPill.classList.add('hidden');
    logoutBtn.classList.add('hidden');
}

function showApp() {
    document.body.classList.remove('auth-mode');
    authPanel.classList.add('hidden');
    appTabs.classList.remove('hidden');
    appWorkspace.classList.remove('hidden');
    const name = sessionStorage.getItem(USER_NAME_KEY);
    userNameSpan.textContent = name || '';
    userPill.classList.toggle('hidden', !name);
    logoutBtn.classList.remove('hidden');
}

// Todas as chamadas à API passam por aqui: injeta o Bearer token e,
// em 401, limpa a sessão e volta para a tela de login.
async function apiFetch(path, options = {}) {
    const headers = { ...(options.headers || {}) };
    const token = getToken();
    if (token) headers['Authorization'] = `Bearer ${token}`;

    const res = await fetch(`${API_BASE_URL}${path}`, { ...options, headers });

    if (res.status === 401 && !path.startsWith('/auth/')) {
        clearSession();
        showAuth();
        showAuthMessage('Sua sessão expirou. Entre novamente.', 'error');
    }

    return res;
}

async function handleAuthSubmit(path, data, form) {
    try {
        const res = await apiFetch(path, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(data)
        });
        if (!res.ok) throw new Error(await readErrorMessage(res, 'Não foi possível autenticar.'));

        saveSession(await res.json());
        form.reset();
        showApp();
        loadClients();
        loadContracts();
        loadReceiptsTable();
    } catch (err) { showAuthMessage(err.message, 'error'); }
}

loginForm.addEventListener('submit', (e) => {
    e.preventDefault();
    handleAuthSubmit('/auth/login', {
        email: document.getElementById('loginEmail').value,
        password: document.getElementById('loginPassword').value
    }, loginForm);
});

registerForm.addEventListener('submit', (e) => {
    e.preventDefault();
    handleAuthSubmit('/auth/register', {
        name: document.getElementById('registerName').value,
        email: document.getElementById('registerEmail').value,
        password: document.getElementById('registerPassword').value
    }, registerForm);
});

document.getElementById('auth-switch-btn').addEventListener('click', () => {
    const showingLogin = !loginForm.classList.contains('hidden');
    loginForm.classList.toggle('hidden', showingLogin);
    registerForm.classList.toggle('hidden', !showingLogin);
    document.getElementById('auth-title').textContent = showingLogin ? 'Criar conta' : 'Entrar';
    document.getElementById('auth-switch-text').textContent =
        showingLogin ? 'Já tem conta?' : 'Ainda não tem conta?';
    document.getElementById('auth-switch-btn').textContent =
        showingLogin ? 'Entrar' : 'Cadastre-se';
    authMessageDiv.classList.add('hidden');
});

logoutBtn.addEventListener('click', () => {
    clearSession();
    showAuth();
});

// ==========================================
// CLIENTES
// ==========================================
clientForm.addEventListener('submit', async (e) => {
    e.preventDefault();
    const data = {
        name: document.getElementById('clientName').value,
        email: document.getElementById('clientEmail').value,
        document: document.getElementById('clientDocument').value
    };

    try {
        const res = await apiFetch('/clients', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(data)
        });
        if (!res.ok) throw new Error(await readErrorMessage(res, 'Erro ao cadastrar cliente.'));

        showMessage('Cliente cadastrado!', 'success');
        clientForm.reset();
        loadClients();
    } catch (err) { showMessage(err.message, 'error'); }
});

async function loadClients() {
    try {
        const res = await apiFetch('/clients');
        if (!res.ok) throw new Error(await readErrorMessage(res, 'Erro ao carregar clientes.'));
        const clients = await res.json();

        // 1. Preenche Tabela de Consulta (Atualizado com a coluna Ações)
        const tbody = document.getElementById('clients-table-body');
        tbody.innerHTML = clients.length === 0 ? '<tr><td colspan="4" class="empty-state">Nenhum cliente.</td></tr>' : '';
        clients.forEach(c => {
            tbody.innerHTML += `
                <tr>
                    <td><strong>${escapeHtml(c.name)}</strong></td>
                    <td>${escapeHtml(c.email)}</td>
                    <td>${escapeHtml(c.document)}</td>
                    <td><button class="btn-delete" onclick="deleteClient('${escapeHtml(c.id)}')">Excluir</button></td>
                </tr>`;
        });

        // 2. Preenche Dropdown de Contratos
        selectClient.innerHTML = '<option value="">Selecione um cliente...</option>';
        clients.forEach(c => {
            selectClient.innerHTML += `<option value="${escapeHtml(c.id)}">${escapeHtml(c.name)}</option>`;
        });
    } catch (err) { console.error(err); }
}

// Excluir Cliente: a regra (não excluir cliente com contratos ativos)
// agora é aplicada pelo back-end, que devolve 409. O front só precisa
// confirmar e exibir a mensagem da API.
async function deleteClient(id) {
    try {
        if (!confirm("Tem certeza que deseja excluir este cliente?")) return;

        const res = await apiFetch(`/clients/${id}`, { method: 'DELETE' });
        if (!res.ok) throw new Error(await readErrorMessage(res, 'Erro ao excluir cliente.'));

        showMessage('Cliente excluído com sucesso!', 'success');
        loadClients();
    } catch (err) { showMessage(err.message, 'error'); }
}

// ==========================================
// CONTRATOS
// ==========================================
contractForm.addEventListener('submit', async (e) => {
    e.preventDefault();
    const data = {
        clientId: selectClient.value,
        title: document.getElementById('contractTitle').value,
        totalValue: parseFloat(document.getElementById('contractTotalValue').value),
        // Data sem hora: 'T00:00:00' local, sem converter para UTC,
        // para o dia não deslocar por causa do fuso horário.
        startDate: `${document.getElementById('contractStartDate').value}T00:00:00`
    };

    try {
        const res = await apiFetch('/contracts', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(data)
        });
        if (!res.ok) throw new Error(await readErrorMessage(res, 'Erro ao criar contrato.'));

        showMessage('Contrato criado!', 'success');
        contractForm.reset();
        loadContracts();
    } catch (err) { showMessage(err.message, 'error'); }
});

async function loadContracts() {
    try {
        const res = await apiFetch('/contracts');
        if (!res.ok) throw new Error(await readErrorMessage(res, 'Erro ao carregar contratos.'));
        const contracts = await res.json();

        const tbody = document.getElementById('contracts-table-body');
        tbody.innerHTML = contracts.length === 0 ? '<tr><td colspan="4" class="empty-state">Nenhum contrato.</td></tr>' : '';
        contracts.forEach(c => {
            const date = new Date(c.startDate).toLocaleDateString('pt-BR');
            const statusBadge = contractStatusLabel(c.status);

            tbody.innerHTML += `
                <tr>
                    <td><strong>${escapeHtml(c.title)}</strong></td>
                    <td>${formatCurrency(c.totalValue)}</td>
                    <td>${date}</td>
                    <td>${statusBadge}</td>
                </tr>`;
        });

        selectContract.innerHTML = '<option value="">Selecione um contrato...</option>';
        contracts.forEach(c => {
            selectContract.innerHTML += `<option value="${escapeHtml(c.id)}">${escapeHtml(c.title)} (${formatCurrency(c.totalValue)})</option>`;
        });
    } catch (err) { console.error(err); }
}

// ==========================================
// RECIBOS
// ==========================================
receiptForm.addEventListener('submit', async (e) => {
    e.preventDefault();
    const data = {
        contractId: selectContract.value,
        receiptNumber: document.getElementById('receiptNumber').value,
        grossValue: parseFloat(document.getElementById('grossValue').value),
        customTaxPercentage: parseFloat(document.getElementById('customTaxPercentage').value),
        paymentMethod: document.getElementById('paymentMethod').value
    };

    try {
        const res = await apiFetch('/receipts', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(data)
        });
        if (!res.ok) {
            throw new Error(await readErrorMessage(res, 'Erro ao emitir recibo.'));
        }

        showMessage('Recibo emitido!', 'success');
        receiptForm.reset();
        loadReceiptsTable();
    } catch (err) { showMessage(err.message, 'error'); }
});

async function loadReceiptsTable() {
    try {
        const res = await apiFetch('/receipts');
        if (!res.ok) throw new Error(await readErrorMessage(res, 'Erro ao carregar recibos.'));
        const receipts = await res.json();

        const tbody = document.getElementById('receipts-table-body');
        tbody.innerHTML = receipts.length === 0 ? '<tr><td colspan="7" class="empty-state">Nenhum recibo emitido.</td></tr>' : '';

        receipts.forEach(r => {
            const date = new Date(r.issuedAt).toLocaleDateString('pt-BR');
            tbody.innerHTML += `
                <tr>
                    <td><strong>${escapeHtml(r.receiptNumber)}</strong></td>
                    <td>${formatCurrency(r.grossValue)}</td>
                    <td style="color: var(--danger); font-weight:600;">- ${formatCurrency(r.taxDeductions)}</td>
                    <td style="color: var(--success-text); font-weight:700;">${formatCurrency(r.netValue)}</td>
                    <td><span class="pill-payment">${escapeHtml(r.paymentMethod)}</span></td>
                    <td>${date}</td>
                    <td><button class="btn-delete" onclick="deleteReceipt('${escapeHtml(r.id)}')">Excluir</button></td>
                </tr>`;
        });
    } catch (err) { console.error(err); }
}

async function deleteReceipt(id) {
    if (!confirm('Excluir este recibo?')) return;
    try {
        const res = await apiFetch(`/receipts/${id}`, { method: 'DELETE' });
        if (!res.ok) throw new Error(await readErrorMessage(res, 'Erro ao excluir.'));
        showMessage('Recibo excluído!', 'success');
        loadReceiptsTable();
    } catch (err) { showMessage(err.message, 'error'); }
}

// ==========================================
// INICIALIZAÇÃO
// ==========================================
document.addEventListener('DOMContentLoaded', async () => {
    if (!getToken()) {
        showAuth();
        return;
    }

    // Valida o token guardado e atualiza o nome exibido.
    try {
        const res = await apiFetch('/auth/me');
        if (!res.ok) throw new Error('Sessão inválida.');
        const me = await res.json();
        sessionStorage.setItem(USER_NAME_KEY, me.name || '');
    } catch {
        clearSession();
        showAuth();
        return;
    }

    showApp();
    loadClients();
    loadContracts();
    loadReceiptsTable();
});