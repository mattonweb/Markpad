// Builds render.js and render.css into Markpad.Adapter.Markdown, which embeds them (docs/SDD.md section 2.1).
// KaTeX, highlight.js and Mermaid load only when a document needs them, so each builds into chunks of its own beside
// render.js, and KaTeX's fonts stay separate files. Library mode is not used: it inlines every font into render.css.
import { defineConfig } from 'vite';

export default defineConfig({
  base: './',
  build: {
    outDir: '../../Markpad.Adapter.Markdown/Assets/Web/Render',
    emptyOutDir: true,
    target: 'es2023',
    // Hidden source maps, as the document page's (docs/SDD.md section 12.40).
    sourcemap: 'hidden',
    cssCodeSplit: false,
    // Every font stays a file: the page's Content-Security-Policy allows fonts from its own origin only.
    assetsInlineLimit: 0,
    // Mermaid's layout engines are large chunks, but load only for diagrams that use them.
    chunkSizeWarningLimit: 2500,
    rolldownOptions: {
      input: 'src/render.ts',
      preserveEntrySignatures: 'strict',
      output: {
        entryFileNames: 'render.js',
        chunkFileNames: 'chunks/[name]-[hash].js',
        assetFileNames: (asset) =>
          asset.names.some((name) => name.endsWith('.css')) ? 'render.css' : 'fonts/[name]-[hash][extname]',
      },
    },
  },
});
