// api.js
const API_BASE = 'http://localhost:5000/api';

class SmartSupportApi {
    static async getTickets() {
        const response = await fetch(`${API_BASE}/tickets`);
        const result = await response.json();
        return result.data;
    }

    static async getTicket(id) {
        const response = await fetch(`${API_BASE}/tickets/${id}`);
        const result = await response.json();
        return result.data;
    }

    static async analyzeTicket(id) {
        const response = await fetch(`${API_BASE}/tickets/${id}/analyze`);
        const result = await response.json();
        return result.data;
    }

    static async sendReply(ticketId, message) {
        const response = await fetch(`${API_BASE}/tickets/${ticketId}/messages`, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
            },
            body: JSON.stringify({
                text: message,
                type: 'operator'
            })
        });
        return await response.json();
    }
}