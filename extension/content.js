// Each button is a plain link to wallpaperpicker:save/<id>. Windows hands it to the app, which does the download.
// The extension itself makes no requests, stores nothing and needs no permissions.
function saveLink(id, className) {
  const link = document.createElement('a');
  link.href = `wallpaperpicker:save/${id}`;
  link.className = `wpp ${className}`;
  link.title = 'Save to Wallpaper Picker';
  link.setAttribute('aria-label', link.title);
  link.innerHTML = '<svg viewBox="0 0 24 24" aria-hidden="true"><path d="M12 4v11m-5-5 5 5 5-5M5 20h14"/></svg>';
  link.addEventListener('click', event => {
    event.stopPropagation();
    link.classList.add('wpp-sent');
    setTimeout(() => link.classList.remove('wpp-sent'), 1500);
  });
  return link;
}

function add() {
  const picture = document.querySelector('#wallpaper[data-wallpaper-id]');
  const tools = document.querySelector('[data-storage-id="showcase-tools"]');
  if (picture && tools && !tools.querySelector('.wpp')) {
    const link = saveLink(picture.dataset.wallpaperId, 'wpp-main');
    link.append('Save to Wallpaper Picker');
    tools.querySelector('h2')?.after(link);
  }
  for (const thumb of document.querySelectorAll('figure.thumb[data-wallpaper-id]:not(.wpp-ready)')) {
    thumb.classList.add('wpp-ready');
    thumb.append(saveLink(thumb.dataset.wallpaperId, 'wpp-thumb'));
  }
}

add();
// Wallhaven loads more pictures as you scroll.
let waiting = false;
new MutationObserver(() => {
  if (waiting) return;
  waiting = true;
  setTimeout(() => { waiting = false; add(); }, 200);
}).observe(document.body, { childList: true, subtree: true });
