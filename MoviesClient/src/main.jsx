import React, { useState } from 'react';
import { createRoot } from 'react-dom/client';
import './style.css';

const api = import.meta.env.VITE_API_URL || 'https://localhost:7006';
const sessionKey = 'movies-api-pr11-session';

function restoreSession() {
  try {
    const session = JSON.parse(sessionStorage.getItem(sessionKey));
    return Date.parse(session?.expiresAt) > Date.now() ? session : null;
  } catch {
    return null;
  }
}

async function request(path, { method = 'GET', body, token } = {}) {
  const headers = {};
  if (body) headers['Content-Type'] = 'application/json';
  if (token) headers.Authorization = `Bearer ${token}`;
  const response = await fetch(new URL(path, api), {
    method,
    headers,
    body: body && JSON.stringify(body),
    signal: AbortSignal.timeout(10000),
  });
  const result = await response.text();
  return {
    status: response.status,
    body: result && response.headers.get('content-type')?.includes('json') ? JSON.parse(result) : result,
    retryAfter: response.headers.get('retry-after'),
  };
}

function App() {
  const [session, setSession] = useState(restoreSession);
  const [busy, setBusy] = useState(false);
  const [report, setReport] = useState(null);

  function saveSession(value) {
    if (value) sessionStorage.setItem(sessionKey, JSON.stringify(value));
    else sessionStorage.removeItem(sessionKey);
    setSession(value);
  }

  async function run(label, action) {
    setBusy(true);
    setReport(null);
    try {
      const result = await action();
      setReport({ label, ...result });
    } catch {
      const differentDemoPort = window.location.port === '5174';
      setReport({
        label,
        message: differentDemoPort
          ? 'Браузер заблокировал запрос с проверочного порта 5174. Если API запущен, откройте Console (F12), чтобы подтвердить отказ CORS.'
          : 'Браузер не получил доступ к ответу API. Проверьте запуск API, доверие к HTTPS-сертификату и сообщения CORS в Console (F12).',
      });
    } finally {
      setBusy(false);
    }
  }

  function authenticate(event) {
    event.preventDefault();
    const form = event.currentTarget;
    const mode = event.nativeEvent.submitter?.value === 'register' ? 'register' : 'login';
    const credentials = Object.fromEntries(new FormData(form));
    form.elements.password.value = '';

    run(`POST /api/auth/${mode}`, async () => {
      const result = await request(`/api/auth/${mode}`, { method: 'POST', body: credentials });
      if (result.body?.accessToken) {
        saveSession(result.body);
        const profile = await request('/api/auth/me', { token: result.body.accessToken });
        return { ...profile, label: 'GET /api/auth/me', message: `Токен получен (HTTP ${result.status}). Ниже ответ защищённого GET /api/auth/me.` };
      }
      return result;
    });
  }

  function access(path, useToken = true, options = {}) {
    run(`${options.method ?? 'GET'} ${path}`, () => request(path, {
      ...options, token: useToken ? session?.accessToken : undefined,
    }));
  }

  return (
    <main>
      <header>
        <p className="kicker">Movies API</p>
        <h1>Проверка доступа</h1>
        <dl className="addresses">
          <div><dt>Клиент</dt><dd>{window.location.origin}</dd></div>
          <div><dt>API</dt><dd>{api}</dd></div>
        </dl>
      </header>

      <div className="panels">
        <section>
          <h2>Учётная запись</h2>
          {session && <p className="session">{session.user.login} · {session.user.role}</p>}
          <form onSubmit={authenticate}>
            <label>Логин<input name="login" autoComplete="username" required maxLength={100} /></label>
            <label>Пароль<input name="password" autoComplete="current-password" type="password" required maxLength={128} /></label>
            <div className="actions">
              <button disabled={busy} value="login">Войти</button>
              <button disabled={busy} value="register" className="secondary">Зарегистрироваться</button>
              {session && <button type="button" className="secondary" disabled={busy} onClick={() => { saveSession(null); setReport(null); }}>Выйти</button>}
            </div>
          </form>
        </section>

        <section>
          <h2>Запросы к API</h2>
          <div className="actions">
            <button type="button" disabled={busy} onClick={() => access('/api/auth/me')}>Мой профиль</button>
            <button type="button" disabled={busy} onClick={() => access('/api/auth/me', false)}>Профиль без токена</button>
            <button type="button" disabled={busy} className="secondary" onClick={() => access('/api/auth/admin')}>Раздел администратора</button>
            <button type="button" disabled={busy} className="secondary" onClick={() => access('/api/Movies?api-version=1.0')}>Список фильмов</button>
          </div>
          <form className="inline" onSubmit={(event) => {
            event.preventDefault();
            const { movieId, customer } = Object.fromEntries(new FormData(event.currentTarget));
            access('/api/Rentals', true, { method: 'POST', body: { movieId: Number(movieId), customer } });
          }}>
            <label>ID фильма<input name="movieId" type="number" min="1" required /></label>
            <label>Клиент<input name="customer" required maxLength={120} /></label>
            <button disabled={busy}>Забронировать</button>
          </form>
          <form className="inline" onSubmit={(event) => {
            event.preventDefault();
            const { id } = Object.fromEntries(new FormData(event.currentTarget));
            const returning = event.nativeEvent.submitter?.value === 'return';
            access(`/api/Rentals/${id}${returning ? '/return' : ''}`, true,
              { method: returning ? 'POST' : 'GET' });
          }}>
            <label>ID бронирования<input name="id" type="number" min="1" required /></label>
            <div className="actions">
              <button disabled={busy} value="read">Открыть бронь</button>
              <button disabled={busy} value="return" className="secondary">Вернуть фильм</button>
            </div>
          </form>
        </section>
      </div>

      <section className="result" aria-live="polite">
        <h2>Ответ сервера</h2>
        {busy && <p>Ожидание ответа…</p>}
        {!busy && !report && <p>Выполните запрос, чтобы увидеть результат.</p>}
        {report && <>
          <p className="status" data-error={!report.status || report.status >= 400}>
            {report.label}{report.status ? ` · HTTP ${report.status}` : ' · Ответ недоступен'}
          </p>
          {report.retryAfter && <p>Повторить через {report.retryAfter} сек.</p>}
          {report.message && <p>{report.message}</p>}
          {report.body && <pre>{typeof report.body === 'string' ? report.body : JSON.stringify(report.body, null, 2)}</pre>}
        </>}
      </section>
    </main>
  );
}

createRoot(document.getElementById('root')).render(<App />);
