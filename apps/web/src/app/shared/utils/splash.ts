/** Fades out and removes the splash screen from index.html. Safe to call when there is none. */
export function hideSplash(doc: Document = document): void {
  const splash = doc.getElementById('splash');
  if (!splash) {
    return;
  }
  splash.classList.add('splash-hide');
  // The CSS fade takes 300ms. With reduced motion there is no transition, so also remove on a timer.
  const remove = () => splash.remove();
  splash.addEventListener('transitionend', remove, { once: true });
  setTimeout(remove, 400);
}
