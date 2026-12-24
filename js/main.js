(() => {
  const body = document.body;
  const toggle = document.querySelector('.theme-toggle');
  const icon = toggle?.querySelector('i');
  const loader = document.querySelector('.page-loader');

  // One place to put a reference in front of the visitor when something on the page breaks.
  const showNotice = (text) => {
    let notice = document.getElementById('page-notice');
    if (!notice) {
      notice = document.createElement('p');
      notice.id = 'page-notice';
      notice.className = 'form-notice';
      notice.setAttribute('role', 'status');
      document.body.appendChild(notice);
    }
    notice.textContent = text;
  };

  // Nothing on this page is allowed to die silently: an uncaught error or a rejected promise now
  // leaves a reference in front of the visitor instead of a page that quietly stopped working.
  if (window.ProblemLog) window.ProblemLog.install(window, showNotice);

  // Restore the visitor's theme preference. A blocked store used to throw here and take the whole
  // page's behaviour with it, because every handler below is registered in this one block.
  let savedTheme = null;
  try {
    savedTheme = localStorage.getItem('mealify-theme');
  } catch (e) {
    const problem = window.ProblemLog
      ? window.ProblemLog.record('theme', 'localStorage refused to be read: ' + e.message)
      : null;
    showNotice('This browser would not let the page read its saved theme.' +
      (problem ? ' Reference ' + problem.reference + '.' : ''));
  }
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
    try {
      localStorage.setItem('mealify-theme', body.classList.contains('dark-mode') ? 'dark' : 'light');
    } catch (e) {
      // The theme still switched for this visit; only remembering it failed.
      const problem = window.ProblemLog
        ? window.ProblemLog.record('theme', 'localStorage refused the write: ' + e.message)
        : null;
      showNotice('The theme changed for this visit, but this browser would not remember it.' +
        (problem ? ' Reference ' + problem.reference + '.' : ''));
    }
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
      try {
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
      } catch (e) {
        const problem = window.ProblemLog
          ? window.ProblemLog.record('form', 'the form handler failed: ' + e.message)
          : null;
        showNotice('That form could not be sent.' +
          (problem ? ' Reference ' + problem.reference + '.' : ''));
      }
    });
  });
})();
