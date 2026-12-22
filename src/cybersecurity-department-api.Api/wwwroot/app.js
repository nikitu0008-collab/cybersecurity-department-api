var API = '/api/auth';

var authBox = document.getElementById('auth-box');
var accountBox = document.getElementById('account-box');

var tabLogin = document.getElementById('tab-login');
var tabRegister = document.getElementById('tab-register');

var loginForm = document.getElementById('login-form');
var registerForm = document.getElementById('register-form');

var loginEmail = document.getElementById('login-email');
var loginPassword = document.getElementById('login-password');
var loginError = document.getElementById('login-error');
var loginOk = document.getElementById('login-ok');

var regEmail = document.getElementById('reg-email');
var regPassword = document.getElementById('reg-password');
var regConfirm = document.getElementById('reg-confirm');
var regName = document.getElementById('reg-name');
var regPhone = document.getElementById('reg-phone');
var registerError = document.getElementById('register-error');

function clearBox(box) {
    box.textContent = '';
    box.style.display = 'none';
}

function showError(box, status, message) {
    box.textContent = 'Ошибка ' + status + ': ' + message;
    box.style.display = 'block';
}

function showLogin() {
    authBox.classList.remove('hidden');
    accountBox.classList.add('hidden');
    loginForm.classList.remove('hidden');
    registerForm.classList.add('hidden');
    tabLogin.classList.add('active');
    tabRegister.classList.remove('active');
    clearBox(loginError);
    clearBox(registerError);
    loginOk.textContent = '';
}

function showRegister() {
    authBox.classList.remove('hidden');
    accountBox.classList.add('hidden');
    loginForm.classList.add('hidden');
    registerForm.classList.remove('hidden');
    tabRegister.classList.add('active');
    tabLogin.classList.remove('active');
    clearBox(loginError);
    clearBox(registerError);
    loginOk.textContent = '';
}

function showAccount(user) {
    authBox.classList.add('hidden');
    accountBox.classList.remove('hidden');
    document.getElementById('user-name').textContent = user.fullName || '';
    document.getElementById('user-email').textContent = user.email || '';
    document.getElementById('user-phone').textContent = user.phone || 'не указан';
}

async function getJson(response) {
    try {
        return await response.json();
    } catch (e) {
        return null;
    }
}

function getErrorMessage(data, response) {
    if (data && data.detail) {
        return data.detail;
    }
    if (data && data.title) {
        return data.title;
    }
    return response.statusText || 'что-то пошло не так';
}

tabLogin.addEventListener('click', showLogin);
tabRegister.addEventListener('click', showRegister);

loginForm.addEventListener('submit', async function (e) {
    e.preventDefault();
    clearBox(loginError);

    var email = loginEmail.value.trim();
    var password = loginPassword.value;

    if (!email || !password) {
        showError(loginError, 400, 'Заполни email и пароль');
        return;
    }

    try {
        var response = await fetch(API + '/login', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ email: email, password: password })
        });
        var data = await getJson(response);

        if (!response.ok) {
            showError(loginError, response.status, getErrorMessage(data, response));
            return;
        }

        localStorage.setItem('cib_user', JSON.stringify(data));
        loginPassword.value = '';
        showAccount(data);
    } catch (err) {
        loginError.textContent = 'Ошибка сети: сервер не отвечает. Проверь, запущен ли API.';
        loginError.style.display = 'block';
    }
});

registerForm.addEventListener('submit', async function (e) {
    e.preventDefault();
    clearBox(registerError);

    var email = regEmail.value.trim();
    var password = regPassword.value;
    var confirm = regConfirm.value;
    var fullName = regName.value.trim();
    var phone = regPhone.value.trim();

    if (password !== confirm) {
        showError(registerError, 400, 'Пароли не совпадают');
        return;
    }

    try {
        var response = await fetch(API + '/register', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                email: email,
                password: password,
                confirmPassword: confirm,
                fullName: fullName,
                phone: phone
            })
        });
        var data = await getJson(response);

        if (!response.ok) {
            showError(registerError, response.status, getErrorMessage(data, response));
            return;
        }

        regPassword.value = '';
        regConfirm.value = '';
        loginEmail.value = data.email;
        loginPassword.value = '';
        showLogin();
        loginOk.textContent = 'Аккаунт создан, теперь войди.';
        loginPassword.focus();
    } catch (err) {
        registerError.textContent = 'Ошибка сети: сервер не отвечает. Проверь, запущен ли API.';
        registerError.style.display = 'block';
    }
});

document.getElementById('logout-btn').addEventListener('click', function () {
    localStorage.removeItem('cib_user');
    loginPassword.value = '';
    showLogin();
});

try {
    var saved = localStorage.getItem('cib_user');
    if (saved) {
        var user = JSON.parse(saved);
        if (user && user.email) {
            showAccount(user);
        } else {
            localStorage.removeItem('cib_user');
            showLogin();
        }
    } else {
        showLogin();
    }
} catch (e) {
    localStorage.removeItem('cib_user');
    showLogin();
}
