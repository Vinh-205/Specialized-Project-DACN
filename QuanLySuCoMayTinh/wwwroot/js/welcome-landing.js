const ticker = document.querySelector('#ticker-track');
const tickerToggle = document.querySelector('.ticker-toggle');

function updateTickerLabel() {
  const paused = ticker.classList.contains('paused');
  const english = document.documentElement.lang === 'en';
  const label = english
    ? (paused ? 'Resume scrolling text' : 'Pause scrolling text')
    : (paused ? 'Tiếp tục dòng chữ chạy' : 'Tạm dừng dòng chữ chạy');
  tickerToggle.setAttribute('aria-label', label);
  tickerToggle.firstElementChild.textContent = paused ? '▷' : 'Ⅱ';
}

tickerToggle.addEventListener('click', () => {
  ticker.classList.toggle('paused');
  updateTickerLabel();
});
addEventListener('sitelanguagechange', updateTickerLabel);
updateTickerLabel();

const principle = document.querySelector('.principle');
const principleImage = principle.querySelector('img');
const reducedMotion = matchMedia('(prefers-reduced-motion: reduce)');
let framePending = false;
let principleVisible = false;

function updateParallax() {
  framePending = false;
  if (!principleVisible || reducedMotion.matches) return;

  const bounds = principle.getBoundingClientRect();
  const midpoint = bounds.top + bounds.height / 2;
  const travel = Math.min(58, bounds.height * .14);
  const progress = (midpoint - innerHeight / 2) / ((innerHeight + bounds.height) / 2);
  const offset = Math.max(-travel, Math.min(travel, progress * travel));
  principleImage.style.transform = `translateY(${offset}px)`;
}

function scheduleParallax() {
  if (!principleVisible || reducedMotion.matches || framePending) return;
  framePending = true;
  requestAnimationFrame(updateParallax);
}

new IntersectionObserver(([entry]) => {
  principleVisible = entry.isIntersecting;
  scheduleParallax();
}).observe(principle);

addEventListener('scroll', scheduleParallax, { passive: true });
addEventListener('resize', scheduleParallax);
reducedMotion.addEventListener('change', scheduleParallax);
