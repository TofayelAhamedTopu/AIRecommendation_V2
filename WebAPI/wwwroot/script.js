const API_BASE = window.location.origin;
let messageCount = 0;

async function initialize() {
    await fetchStats();
    await fetchGreeting();
}

async function fetchGreeting() {
    try {
        const response = await fetch(`${API_BASE}/api/recommend?query=Introduce yourself and greet me`);
        const data = await response.text();
        appendMessage('ai', data, false);
    } catch (e) {
        const fallback = "Hello\nI am NextGen_AI – your intelligent recommendation assistant.\nI can help you with movie recommendations, technical support questions, and general documents.\nType your question anytime, or enter 'exit' to quit.";
        appendMessage('ai', fallback, false);
    }
}

async function fetchStats() {
    try {
        const response = await fetch(`${API_BASE}/api/recommend?query=Show database statistics`);
        if (!response.ok) return;
        const data = await response.text();
        
        const movieMatch = data.match(/Movies:\s*(\d+)/i);
        const supportMatch = data.match(/Support:\s*(\d+)/i);
        const docMatch = data.match(/Documents:\s*(\d+)/i);
        const historyMatch = data.match(/History:\s*(\d+)/i);

        if(movieMatch) document.getElementById('movie-count').innerText = movieMatch[1];
        if(supportMatch) document.getElementById('support-count').innerText = supportMatch[1];
        if(docMatch) document.getElementById('doc-count').innerText = docMatch[1];

        if(historyMatch) {
            messageCount = parseInt(historyMatch[1]);
            updateChatCountDisplay();
        }
    } catch (e) {
        console.warn("Could not fetch database stats.");
    }
}

async function search() {
    const input = document.getElementById('user-input');
    const query = input.value.trim();
    if (!query) return;

    const loader = document.getElementById('main-loader');
    const sendBtn = document.getElementById('send-btn');

    // Add message to UI
    appendMessage('user', query);
    input.value = '';
    input.style.height = 'auto';

    // Show loading state
    loader.style.display = 'block';
    sendBtn.disabled = true;
    sendBtn.style.opacity = '0.3';

    try {
        const start = Date.now();
        const response = await fetch(`${API_BASE}/api/recommend?query=${encodeURIComponent(query)}`);
        if (!response.ok) throw new Error("API Error");
        
        const data = await response.text();
        
        // Slight artificial delay if response is too fast for the "premium" feel
        const elapsed = Date.now() - start;
        if (elapsed < 400) await new Promise(r => setTimeout(r, 400 - elapsed));

        appendMessage('ai', data);
        
        // Refresh counts from server
        fetchStats();

    } catch (e) {
        appendMessage('ai', "I encountered an error connecting to the intelligence layer. Please check if the WebAPI and Database are active.");
    } finally {
        loader.style.display = 'none';
        sendBtn.disabled = false;
        sendBtn.style.opacity = '1';
        input.focus();
    }
}

function appendMessage(role, text, incrementCount = true) {
    const history = document.getElementById('chat-history');
    const msg = document.createElement('div');
    msg.className = `msg ${role}`;
    msg.innerText = text;
    history.appendChild(msg);
    
    // Smooth scroll
    history.scrollTo({
        top: history.scrollHeight,
        behavior: 'smooth'
    });

    if (incrementCount && role === 'user') {
        // We let the server refresh the count via fetchStats() after search() completes
        // but for immediate feedback we can increment if it's substantive
        const clean = text.trim().toLowerCase();
        if (clean.length > 3 && !['hi', 'hello', 'hey'].includes(clean)) {
            // messageCount++; // Optional: handle locally or wait for server
            // updateChatCountDisplay();
        }
    }
}

function updateChatCountDisplay() {
    const countEl = document.getElementById('chat-count');
    countEl.innerText = messageCount.toString().padStart(2, '0');
}

function clearChat() {
    const history = document.getElementById('chat-history');
    history.innerHTML = '';
    // messageCount = 0; // FIXED: Do not reset global message count on display clear
    updateChatCountDisplay();
    fetchGreeting();
}

// Auto-expanding textarea
const textarea = document.getElementById('user-input');
textarea.addEventListener('input', () => {
    textarea.style.height = 'auto';
    textarea.style.height = (textarea.scrollHeight) + 'px';
});

// Event Listeners
document.getElementById('send-btn').addEventListener('click', search);
textarea.addEventListener('keypress', (e) => {
    if (e.key === 'Enter' && !e.shiftKey) {
        e.preventDefault();
        search();
    }
});
document.getElementById('clear-btn').addEventListener('click', clearChat);

// Initialize
window.addEventListener('DOMContentLoaded', initialize);
