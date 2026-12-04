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
    rolldownOptions: {
      input: 'document.html',
    },
  },
});
