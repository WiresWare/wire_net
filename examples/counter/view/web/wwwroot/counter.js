const countElement = document.getElementById('count');
const errorElement = document.getElementById('error');

function render(value) {
  countElement.textContent = String(value);
}

async function send(signal) {
  const response = await fetch('/api/' + signal, { method: 'POST' });
  const body = await response.json();
  render(body.count);
  errorElement.textContent = body.error || '';
}

document.getElementById('increase').addEventListener('click', () => send('increase'));
document.getElementById('decrease').addEventListener('click', () => send('decrease'));

fetch('/api/count')
  .then(response => response.json())
  .then(body => render(body.count));

// The view subscribes to WireData changes through the server's SSE endpoint.
const events = new EventSource('/api/events');
events.onmessage = message => render(message.data);
