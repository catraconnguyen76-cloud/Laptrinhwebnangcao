window.PetCareUI = {
  toggleMobileMenu() {
    const nav = document.getElementById('pchNavbar');
    if (nav) nav.classList.toggle('mobile-open');
  },

  openModal(id) {
    const el = document.getElementById(id);
    if (el) el.classList.add('open');
  },

  closeModal(id) {
    const el = document.getElementById(id);
    if (el) el.classList.remove('open');
  },

  toast(message, type = 'success') {
    let container = document.getElementById('pchToastContainer');
    if (!container) {
      container = document.createElement('div');
      container.id = 'pchToastContainer';
      container.className = 'pch-toast-container';
      document.body.appendChild(container);
    }
    const toast = document.createElement('div');
    toast.className = `pch-toast ${type}`;
    toast.textContent = message;
    container.appendChild(toast);
    setTimeout(() => {
      toast.remove();
    }, 3600);
  },

  formatCurrency(amount) {
    const num = Number(amount || 0);
    return num.toLocaleString('vi-VN') + 'đ';
  },

  formatPercent(value) {
    const n = Number(value || 0);
    if (!Number.isFinite(n)) return '0.0%';
    const pct = n <= 1.0 ? n * 100.0 : n;
    return Math.max(0, Math.min(100, pct)).toFixed(1) + '%';
  },

  escapeHtml(text) {
    return String(text ?? '')
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;')
      .replace(/'/g, '&#39;');
  },

  getApiBaseUrl() {
    return (window.PETCARE_CONFIG && window.PETCARE_CONFIG.apiBaseUrl) || 'http://localhost:5201';
  },

  async getAuthToken() {
    if (window.PETCARE_CONFIG && window.PETCARE_CONFIG.jwtToken) {
      return window.PETCARE_CONFIG.jwtToken;
    }
    try {
      const resp = await fetch('/Account/Token', { credentials: 'same-origin' });
      if (resp.ok) {
        const data = await resp.json();
        return data.token || '';
      }
    } catch (_) {
      return '';
    }
    return '';
  },

  async extractError(resp, fallback = 'Yêu cầu không thành công.') {
    try {
      const text = await resp.text();
      if (!text) return fallback;
      const data = JSON.parse(text);
      if (data.message) return data.message;
      if (data.errors) {
        const firstKey = Object.keys(data.errors)[0];
        if (firstKey && Array.isArray(data.errors[firstKey]) && data.errors[firstKey].length > 0) {
          return data.errors[firstKey][0];
        }
      }
      if (data.title) return data.title;
      return fallback;
    } catch (_) {
      return fallback;
    }
  }
};

document.addEventListener('click', function (e) {
  if (e.target && e.target.classList && e.target.classList.contains('pch-modal-backdrop')) {
    e.target.classList.remove('open');
  }
});

document.addEventListener('DOMContentLoaded', function () {
  const toggleBtn = document.getElementById('pchChatToggle');
  const closeBtn = document.getElementById('pchChatClose');
  const panel = document.getElementById('pchChatPanel');
  const messagesEl = document.getElementById('pchChatMessages');
  const form = document.getElementById('pchChatForm');
  const input = document.getElementById('pchChatInput');
  const sendBtn = document.getElementById('pchChatSend');

  if (!toggleBtn || !panel || !messagesEl || !form || !input || !sendBtn) return;

  function setOpen(open) {
    panel.classList.toggle('open', open);
    toggleBtn.setAttribute('aria-expanded', open ? 'true' : 'false');
    if (open) {
      setTimeout(() => input.focus(), 60);
    }
  }

  toggleBtn.addEventListener('click', () => setOpen(!panel.classList.contains('open')));
  if (closeBtn) closeBtn.addEventListener('click', () => setOpen(false));

  function scrollToBottom() {
    messagesEl.scrollTop = messagesEl.scrollHeight;
  }

  function appendUserMessage(text) {
    const wrap = document.createElement('div');
    wrap.className = 'pch-chat-msg user';
    wrap.innerHTML = `<div class="pch-chat-bubble">${PetCareUI.escapeHtml(text)}</div>`;
    messagesEl.appendChild(wrap);
    scrollToBottom();
  }

  function appendTyping() {
    const wrap = document.createElement('div');
    wrap.className = 'pch-chat-msg bot';
    wrap.innerHTML = `<div class="pch-chat-bubble pch-chat-typing">Trợ lý ML.NET đang phân tích...</div>`;
    messagesEl.appendChild(wrap);
    scrollToBottom();
    return wrap;
  }

  function appendBotResponse(data) {
    const wrap = document.createElement('div');
    wrap.className = 'pch-chat-msg bot';

    const intentLabel = data.intentLabel || data.detectedIntent || 'AI Assistant';
    const confText = PetCareUI.formatPercent(data.confidence);
    const replyHtml = PetCareUI.escapeHtml(data.reply || '').replace(/\n/g, '<br />');

    let servicesHtml = '';
    if (Array.isArray(data.suggestedServices) && data.suggestedServices.length > 0) {
      servicesHtml = `<div class="pch-chat-services">` + data.suggestedServices.map(s => {
        const img = s.imageUrl || '/images/service-grooming.jpg';
        return `
          <a href="/Bookings/Create?serviceId=${encodeURIComponent(s.serviceId)}" class="pch-chat-service-card">
            <img src="${PetCareUI.escapeHtml(img)}" alt="${PetCareUI.escapeHtml(s.name)}" />
            <div style="min-width:0; flex:1;">
              <div class="pch-chat-svc-name">${PetCareUI.escapeHtml(s.name)}</div>
              <div class="pch-chat-svc-meta">${PetCareUI.escapeHtml(s.categoryName)} • ${Number(s.durationMinutes || 0)} phút</div>
            </div>
            <div class="pch-chat-svc-price">${PetCareUI.formatCurrency(s.price)}</div>
          </a>`;
      }).join('') + `</div>`;
    }

    let actionsHtml = '';
    if (Array.isArray(data.quickActions) && data.quickActions.length > 0) {
      actionsHtml = `<div class="pch-chat-actions">` + data.quickActions.map(a =>
        `<a href="${PetCareUI.escapeHtml(a.url || '/Services')}" class="pch-chat-action-link">${PetCareUI.escapeHtml(a.label)} →</a>`
      ).join('') + `</div>`;
    }

    wrap.innerHTML = `
      <div class="pch-chat-bubble">
        <div class="pch-chat-meta-row">
          <span class="pch-badge pch-badge-secondary">${PetCareUI.escapeHtml(intentLabel)}</span>
          <span class="pch-chat-conf">Độ tin cậy: ${confText}</span>
        </div>
        <div class="pch-chat-reply-text">${replyHtml}</div>
        ${servicesHtml}
        ${actionsHtml}
      </div>`;
    messagesEl.appendChild(wrap);
    scrollToBottom();
  }

  function appendErrorMessage(msg) {
    const wrap = document.createElement('div');
    wrap.className = 'pch-chat-msg bot';
    wrap.innerHTML = `<div class="pch-chat-bubble" style="border-color: var(--pch-danger); color: var(--pch-danger);">${PetCareUI.escapeHtml(msg)}</div>`;
    messagesEl.appendChild(wrap);
    scrollToBottom();
  }

  async function sendChatMessage(rawText) {
    const message = (rawText || '').trim();
    if (!message) return;

    appendUserMessage(message);
    input.value = '';
    sendBtn.disabled = true;
    const typingEl = appendTyping();

    try {
      const resp = await fetch(`${PetCareUI.getApiBaseUrl()}/api/ml/chat`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ message })
      });

      typingEl.remove();
      if (!resp.ok) {
        const errText = await PetCareUI.extractError(resp, 'Không thể kết nối trợ lý AI lúc này.');
        appendErrorMessage(errText);
        return;
      }

      const data = await resp.json();
      appendBotResponse(data);
    } catch (_) {
      typingEl.remove();
      appendErrorMessage('Không thể kết nối đến máy chủ API ML.NET.');
    } finally {
      sendBtn.disabled = false;
      input.focus();
    }
  }

  form.addEventListener('submit', function (e) {
    e.preventDefault();
    sendChatMessage(input.value);
  });

  document.querySelectorAll('.pch-chat-chip').forEach(chip => {
    chip.addEventListener('click', () => {
      const prompt = chip.getAttribute('data-chip') || chip.textContent || '';
      sendChatMessage(prompt);
    });
  });
});
