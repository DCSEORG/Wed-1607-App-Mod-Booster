// Chat functionality with HTML escaping and formatting
(function() {
    const chatMessages = document.getElementById('chat-messages');
    const chatInput = document.getElementById('chat-input');
    const sendButton = document.getElementById('send-button');
    const loadingIndicator = document.getElementById('loading');

    function escapeHtml(unsafe) {
        return unsafe
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;")
            .replace(/'/g, "&#039;");
    }

    function formatMessage(text) {
        // First escape all HTML
        text = escapeHtml(text);
        
        // Then apply safe formatting transformations
        // Bold text
        text = text.replace(/\*\*(.+?)\*\*/g, '<strong>$1</strong>');
        
        // Numbered lists
        text = text.replace(/(\d+\.\s.+?)(?=\n|$)/g, '<li>$1</li>');
        if (text.includes('<li>')) {
            text = text.replace(/(<li>[\s\S]+<\/li>)/g, '<ol>$1</ol>');
        }
        
        // Bullet lists
        text = text.replace(/^[-*]\s(.+?)$/gm, '<li>$1</li>');
        if (text.includes('<li>') && !text.includes('<ol>')) {
            text = text.replace(/(<li>[\s\S]+<\/li>)/g, '<ul>$1</ul>');
        }
        
        // Line breaks
        text = text.replace(/\n/g, '<br>');
        
        return text;
    }

    function addMessage(content, isUser) {
        const messageDiv = document.createElement('div');
        messageDiv.className = `message ${isUser ? 'user-message' : 'bot-message'}`;
        
        const contentDiv = document.createElement('div');
        contentDiv.className = 'message-content';
        
        if (isUser) {
            contentDiv.innerHTML = `<strong>You:</strong> ${formatMessage(content)}`;
        } else {
            contentDiv.innerHTML = `<strong>AI Assistant:</strong> ${formatMessage(content)}`;
        }
        
        messageDiv.appendChild(contentDiv);
        chatMessages.appendChild(messageDiv);
        chatMessages.scrollTop = chatMessages.scrollHeight;
    }

    async function sendMessage() {
        const message = chatInput.value.trim();
        if (!message) return;

        addMessage(message, true);
        chatInput.value = '';
        chatInput.disabled = true;
        sendButton.disabled = true;
        loadingIndicator.style.display = 'flex';

        try {
            const response = await fetch('/api/ChatApi', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                },
                body: JSON.stringify({ message: message })
            });

            if (!response.ok) {
                throw new Error('Failed to get response from server');
            }

            const data = await response.json();
            addMessage(data.message, false);
        } catch (error) {
            console.error('Error:', error);
            addMessage('Sorry, I encountered an error. Please try again.', false);
        } finally {
            chatInput.disabled = false;
            sendButton.disabled = false;
            loadingIndicator.style.display = 'none';
            chatInput.focus();
        }
    }

    sendButton.addEventListener('click', sendMessage);
    
    chatInput.addEventListener('keypress', function(e) {
        if (e.key === 'Enter' && !e.shiftKey) {
            e.preventDefault();
            sendMessage();
        }
    });

    chatInput.focus();
})();
