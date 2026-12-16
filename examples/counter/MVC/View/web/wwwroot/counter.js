const page = document.querySelector('main');
const countElement = document.getElementById('count');
const errorElement = document.getElementById('error');
const statusElement = document.getElementById('status');
const increaseButton = document.getElementById('increase');
const decreaseButton = document.getElementById('decrease');

let busy = false;

function setBusy(value) {
  busy = value;
  increaseButton.disabled = value;
  decreaseButton.disabled = value;
  page.setAttribute('aria-busy', String(value));
  statusElement.textContent = value ? 'Working…' : '';
}

function render(value) {
  countElement.textContent = String(value);
}

async function send(signal) {
  if (busy) return;
  setBusy(true);
  errorElement.textContent = '';
  try {
    const response = await fetch('/api/' + signal, { method: 'POST' });
    if (!response.ok) throw new Error('Request failed: HTTP ' + response.status);
    const body = await response.json();
    render(body.count);
    errorElement.textContent = body.error || '';
  } catch (error) {
    errorElement.textContent = String(error);
  } finally {
    // Mirrors CounterButton's whenComplete in the Dart example.
    setBusy(false);
  }
}

increaseButton.addEventListener('click', () => send('increase'));
decreaseButton.addEventListener('click', () => send('decrease'));

async function initialize() {
  setBusy(true);
  try {
    const response = await fetch('/api/count');
    if (!response.ok) throw new Error('Request failed: HTTP ' + response.status);
    const body = await response.json();
    render(body.count);
  } catch (error) {
    errorElement.textContent = String(error);
  } finally {
    setBusy(false);
  }
}
initialize();

// The view subscribes to WireData changes through the server's SSE endpoint.
const events = new EventSource('/api/events');
events.onmessage = message => render(message.data);
