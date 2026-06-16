document.addEventListener('DOMContentLoaded', function () {
    const widget = document.getElementById('chatbot-widget');
    if (!widget) return;

    const toggle = document.getElementById('chatbot-toggle');
    const panel = document.getElementById('chatbot-panel');
    const closeBtn = document.getElementById('chatbot-close');
    const clearBtn = document.getElementById('chatbot-clear');
    const form = document.getElementById('chatbot-form');
    const input = document.getElementById('chatbot-input');
    const messages = document.getElementById('chatbot-messages');
    const sendBtn = document.getElementById('chatbot-send');

    if (!toggle || !panel || !messages) return;

    let welcomeLoaded = false;
    let isOpen = false;

    function formatMarkdown(text) {
        if (!text) return '';
        return text
            .replace(/\*\*(.*?)\*\*/g, '<strong>$1</strong>')
            .replace(/\[(.*?)\]\((.*?)\)/g, '<a href="$2">$1</a>')
            .replace(/\n/g, '<br>');
    }

    function appendMessage(role, content, usedLlm) {
        const div = document.createElement('div');
        div.className = 'chat-msg ' + (role === 'user' ? 'user' : 'bot');
        if (role === 'bot') {
            const tag = usedLlm
                ? '<span class="rag-tag">RAG + AI</span>'
                : '<span class="rag-tag">RAG</span>';
            div.innerHTML = tag + formatMarkdown(content);
        } else {
            div.textContent = content;
        }
        messages.appendChild(div);
        messages.scrollTop = messages.scrollHeight;
    }

    function showTyping() {
        hideTyping();
        const div = document.createElement('div');
        div.className = 'chat-msg typing';
        div.id = 'chat-typing';
        div.innerHTML = '<i class="bi bi-three-dots"></i> Đang tư vấn...';
        messages.appendChild(div);
        messages.scrollTop = messages.scrollHeight;
    }

    function hideTyping() {
        const el = document.getElementById('chat-typing');
        if (el) el.remove();
    }

    function openPanel() {
        panel.classList.remove('d-none');
        panel.style.display = 'flex';
        isOpen = true;
        loadWelcome();
        setTimeout(function () { input.focus(); }, 100);
    }

    function closePanel() {
        panel.classList.add('d-none');
        panel.style.display = 'none';
        isOpen = false;
    }

    async function loadWelcome() {
        if (welcomeLoaded) return;
        appendMessage('bot', 'Xin chào! Tôi là trợ lý RAG LinhKienPC. Hỏi tôi về CPU, VGA, RAM, SSD...', false);
        welcomeLoaded = true;

        try {
            const res = await fetch('/Chatbot/Welcome');
            if (res.ok) {
                const data = await res.json();
                if (data.message && messages.children.length === 1) {
                    messages.innerHTML = '';
                    appendMessage('bot', data.message, false);
                }
            }
        } catch (e) {
            console.warn('Chatbot welcome API:', e);
        }
    }

    async function sendMessage(text) {
        if (!text || !text.trim()) return;

        appendMessage('user', text.trim());
        input.value = '';
        sendBtn.disabled = true;
        showTyping();

        try {
            const res = await fetch('/Chatbot/Send', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ message: text.trim() })
            });
            const data = await res.json();
            hideTyping();
            appendMessage('bot', data.reply || 'Không có phản hồi.', data.usedLlm || false);
        } catch (e) {
            hideTyping();
            appendMessage('bot', 'Lỗi kết nối server. Chatbot RAG vẫn hoạt động offline - thử hỏi lại sau vài giây.', false);
            console.error('Chatbot send error:', e);
        } finally {
            sendBtn.disabled = false;
            input.focus();
        }
    }

    toggle.addEventListener('click', function (e) {
        e.preventDefault();
        e.stopPropagation();
        if (isOpen) closePanel();
        else openPanel();
    });

    if (closeBtn) closeBtn.addEventListener('click', closePanel);

    if (clearBtn) {
        clearBtn.addEventListener('click', async function () {
            try { await fetch('/Chatbot/Clear', { method: 'POST' }); } catch (e) { /* ignore */ }
            messages.innerHTML = '';
            welcomeLoaded = false;
            loadWelcome();
        });
    }

    if (form) {
        form.addEventListener('submit', function (e) {
            e.preventDefault();
            sendMessage(input.value);
        });
    }

    document.querySelectorAll('.suggest-chip').forEach(function (chip) {
        chip.addEventListener('click', function () {
            if (!isOpen) openPanel();
            sendMessage(chip.dataset.msg);
        });
    });
});