// Paper is white: a report printed in the dark theme (the default) comes out as
// light text on a white background whenever the browser does not print backgrounds (its
// default setting). So we always print in the light theme, then give back
// the chosen theme on screen — reporting PDF export as well as Ctrl+P.
export function printInLightTheme(root = document.documentElement, target = window) {
  let restore = false
  const before = () => { restore = root.classList.contains('dark'); root.classList.remove('dark') }
  const after = () => { if (restore) root.classList.add('dark'); restore = false }
  target.addEventListener('beforeprint', before)
  target.addEventListener('afterprint', after)
  return () => { target.removeEventListener('beforeprint', before); target.removeEventListener('afterprint', after) }
}
