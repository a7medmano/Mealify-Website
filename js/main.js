(() => {
  const body = document.body;
  const toggle = document.querySelector('.theme-toggle');
  const icon = toggle?.querySelector('i');
  const loader = document.querySelector('.page-loader');

  // Restore the visitor's theme preference.
  const savedTheme = localStorage.getItem('mealify-theme');
  if (savedTheme === 'dark') body.classList.add('dark-mode');
  const updateThemeButton = () => {
    const dark = body.classList.contains('dark-mode');
    if (icon) icon.className = dark ? 'fa-solid fa-sun fa-2x' : 'fa-solid fa-moon fa-2x';
    if (toggle) {
      toggle.setAttribute('aria-pressed', String(dark));
      toggle.setAttribute('aria-label', dark ? 'Switch to light mode' : 'Switch to dark mode');
    }
  };
  updateThemeButton();

  toggle?.addEventListener('click', () => {
    body.classList.toggle('dark-mode');
    localStorage.setItem('mealify-theme', body.classList.contains('dark-mode') ? 'dark' : 'light');
    updateThemeButton();
  });

  // Hide the loading screen once the page and its assets have loaded.
  const hideLoader = () => {
    if (!loader) return;
    loader.classList.add('loader-hidden');
    window.setTimeout(() => loader.remove(), 650);
  };
  if (document.readyState === 'complete') hideLoader();
  else window.addEventListener('load', hideLoader, { once: true });
  window.setTimeout(hideLoader, 3500); // Fallback for slow or blocked assets.

  // Smooth in-page navigation.
  document.querySelectorAll('a[href^="#"]').forEach((link) => {
    link.addEventListener('click', (event) => {
      const target = document.querySelector(link.getAttribute('href'));
      if (target) {
        event.preventDefault();
        target.scrollIntoView({ behavior: 'smooth', block: 'start' });
      }
    });
  });

  // Keep demo forms local: validate and show clear feedback without a backend.
  document.querySelectorAll('.form form, .newsletter-form').forEach((form) => {
    form.addEventListener('submit', (event) => {
      event.preventDefault();
      if (!form.reportValidity()) return;
      const message = form.classList.contains('newsletter-form')
        ? 'Thanks for subscribing! This demo form is not connected to a mailing service yet.'
        : 'Thanks for your message! This demo form is not connected to a server yet.';
      let notice = form.querySelector('.form-notice');
      if (!notice) {
        notice = document.createElement('p');
        notice.className = 'form-notice';
        notice.setAttribute('role', 'status');
        form.appendChild(notice);
      }
      notice.textContent = message;
      form.reset();
    });
  });
})();
