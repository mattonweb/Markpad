// Builds the document page into Markpad.Application.Desktop, which embeds it and serves it from https://app.markpad/
// (docs/SDD.md sections 2.1 and 4.3). The render package is not bundled here: the page loads it from
// https://app.markpad/render/, served from Markpad.Adapter.Markdown, so exported HTML can share it.
import { defineConfig } from 'vite';

export default defineConfig({
  base: '/',
  build: {
    outDir: '../../Markpad.Application.Desktop/Assets/Web/Document',
    emptyOutDir: true,
    target: 'es2023',
    // Source maps for reading a logged page error back to the source (docs/SDD.md section 12.40): written beside the
    // scripts, which do not name them, and left out of the app by WebBuild.targets; each release publishes them.
    sourcemap: 'hidden',
    // CodeMirror with its Markdown language, which colors HTML, CSS and JavaScript inside Markdown, is about 550 kB.
    // The page loads it once, from the app itself.
    chunkSizeWarningLimit: 800,
    rolldownOptions: {
      input: 'document.html',
    },
  },
});
