import { test, expect } from '@playwright/test';

// ─────────────────────────────────────────────────────────────────────────────
// Helpers
// ─────────────────────────────────────────────────────────────────────────────

/** Mocks the minimum API surface needed to get the page to load cleanly. */
async function setupBasicMocks(page) {
    await page.route('/api/cursos/periodos-letivos', route => route.fulfill({
        status: 200, contentType: 'application/json',
        body: JSON.stringify(['2024.1'])
    }));
    await page.route('/api/estado/check', route => route.fulfill({
        status: 200, contentType: 'application/json',
        body: JSON.stringify([])
    }));
    await page.route('/api/cursos**', route => route.fulfill({
        status: 200, contentType: 'application/json',
        body: JSON.stringify([])
    }));
    await page.route('/api/estado/**', route => route.fulfill({
        status: 200, contentType: 'application/json',
        body: JSON.stringify({})
    }));
}

/** Performs a mocked login and waits for the auth screen to disappear. */
async function loginMocked(page, token = 'test-token', username = 'admin') {
    await page.route('/api/login', route => route.fulfill({
        status: 200, contentType: 'application/json',
        body: JSON.stringify({ success: true, token, username })
    }));
    await page.fill('#authUsername', username);
    await page.fill('#authPassword', 'qualquer_senha');
    await page.click('#btnEntrar');
    await expect(page.locator('#authScreen')).toBeHidden({ timeout: 5000 });
}

// ─────────────────────────────────────────────────────────────────────────────
// Motor de Cálculo de VPC
// ─────────────────────────────────────────────────────────────────────────────

test.describe('Motor de Cálculo de VPC (Frontend)', () => {

    test.beforeEach(async ({ page }) => {
        await setupBasicMocks(page);
    });

    test('1. calcularPeriodo está definida no escopo global', async ({ page }) => {
        await page.goto('/');
        const hasCalcFunc = await page.evaluate(() => typeof calcularPeriodo === 'function');
        expect(hasCalcFunc).toBe(true);
    });

    test('2. VPC simples — mensalidade 1000 com 4 créditos resulta em vpc=250', async ({ page }) => {
        await page.goto('/');

        const result = await page.evaluate(() => {
            // Configura o estado global necessário para o motor funcionar
            // MATRIZ é let = null até um curso ser selecionado, por isso atribuímos o objeto completo
            MATRIZ = { codigo: 'TEST_1', periodos: { 1: [{ cod: 'D1', nome: 'Disc 1', cred_m: 4 }] } };
            STATE.emprestimos = {};
            STATE.periodos = {};
            return calcularPeriodo(1, 1000);
        });

        expect(result.vpc).toBe(250);
        expect(result.totalCalc).toBe(1000);
        expect(result.fechado).toBe(true);
    });

    test('3. Ajuste de centavos (Knapsack/DP) garante totalCalc exato com créditos indivisíveis', async ({ page }) => {
        await page.goto('/');

        const result = await page.evaluate(() => {
            // 100 / 3 créditos (1 cada) = 33.333... → baseVpc = 33.34
            // excesso = round((33.34*3 - 100)*100) = 2 cents
            // knapsack: 2 itens de 1-crédito (creditsScaled=100 cada) cobrem exatamente 200 scaled → fecha
            MATRIZ = { periodos: { 1: [
                { cod: 'D1', nome: 'D1', cred_m: 1 },
                { cod: 'D2', nome: 'D2', cred_m: 1 },
                { cod: 'D3', nome: 'D3', cred_m: 1 },
            ] } };
            STATE.emprestimos = {};
            STATE.periodos = {};
            return calcularPeriodo(1, 100);
        });

        expect(result.totalCalc).toBe(100);
        expect(result.fechado).toBe(true);
    });

    test('4. Disciplina travada (empréstimo) usa lockedVpc, saldo restante divide entre livres', async ({ page }) => {
        await page.goto('/');

        const result = await page.evaluate(() => {
            MATRIZ = { periodos: { 1: [
                { cod: 'D1', nome: 'D1', cred_m: 4 }, // travada em 200
                { cod: 'D2', nome: 'D2', cred_m: 4 }, // livre
            ] } };
            // D1 está emprestada com vpc=200 (800 reais usados)
            STATE.emprestimos = { D1: { vpc: 200, periodoUsou: 2 } };
            STATE.periodos = {};
            return calcularPeriodo(1, 1000);
        });

        // saldoLivre = 1000 - (200 * 4) = 200; vpc livre = 200/4 = 50
        expect(result.valTravado).toBe(800);
        expect(result.vpc).toBe(50);
        expect(result.totalCalc).toBe(1000);
    });
});

// ─────────────────────────────────────────────────────────────────────────────
// Fluxo de Autenticação
// ─────────────────────────────────────────────────────────────────────────────

test.describe('Fluxo de Autenticação', () => {

    test('5. Credenciais inválidas — exibe mensagem de erro e mantém tela de login', async ({ page }) => {
        await setupBasicMocks(page);
        await page.route('/api/login', route => route.fulfill({
            status: 401, contentType: 'application/json',
            body: JSON.stringify({ success: false })
        }));

        await page.goto('/');
        await page.fill('#authUsername', 'usuario_invalido');
        await page.fill('#authPassword', 'senha_errada');
        await page.click('#btnEntrar');

        await expect(page.locator('#authError')).toBeVisible();
        await expect(page.locator('#authScreen')).toBeVisible();
    });

    test('6. Login com sucesso oculta a tela de autenticação', async ({ page }) => {
        await setupBasicMocks(page);
        await page.goto('/');
        await loginMocked(page);

        await expect(page.locator('#authScreen')).toBeHidden();
    });

    test('7. Sessão persistida no sessionStorage mantém usuário logado ao recarregar', async ({ page }) => {
        await setupBasicMocks(page);
        await page.goto('/');
        await loginMocked(page, 'persisted-token', 'testuser');

        // Simula reload mantendo sessionStorage
        await page.reload();

        await expect(page.locator('#authScreen')).toBeHidden();
    });
});

// ─────────────────────────────────────────────────────────────────────────────
// Alerta de Integração Repetida (Concorrência de Dados)
// ─────────────────────────────────────────────────────────────────────────────

test.describe('Alerta de Integração Repetida', () => {

    test('8. Aviso de integração repetida é exibido quando dataIntegracao já está preenchida', async ({ page }) => {
        await setupBasicMocks(page);
        await page.goto('/');
        await loginMocked(page);

        // Injeta STATE.dataIntegracao diretamente e abre o modal
        await page.evaluate(() => {
            STATE.dataIntegracao = '2024-01-15T10:00:00.000Z';
            abrirModalIntegracao();
        });

        await expect(page.locator('#modalRepeatWarning')).toBeVisible();
    });

    test('9. Aviso de integração repetida NÃO é exibido para um curso novo (sem dataIntegracao)', async ({ page }) => {
        await setupBasicMocks(page);
        await page.goto('/');
        await loginMocked(page);

        await page.evaluate(() => {
            STATE.dataIntegracao = null;
            abrirModalIntegracao();
        });

        await expect(page.locator('#modalRepeatWarning')).toBeHidden();
    });
});
