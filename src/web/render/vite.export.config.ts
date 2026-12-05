// Builds the scripts exported HTML carries, into Markpad.Adapter.Markdown beside render.js, which embeds them
// (docs/SDD.md section 2.1). Each is one classic script with every dynamic import inlined: a browser refuses ES
// modules on a page opened from disk. `--mode text` builds export/export-text.js and export/export.css;
// `--mode diagrams` builds export/export-diagrams.js. KaTeX's fonts are written to the fonts folder the page build
// already filled, under the same content-hashed names, so the assembly embeds each font once.
import { defineConfig } from 'vite';

export default defineConfig(({ mode }) => ({
  base: './',
  build: {
    outDir: '../../Markpad.Adapter.Markdown/Assets/Web/Render',
    // The page build empties the render folder first; these builds add to it.
    emptyOutDir: false,
    target: 'es2023',
    cssCodeSplit: false,
    assetsInlineLimit: 0,
    // Mermaid is one large script by design: exported files cannot load chunks.
    chunkSizeWarningLimit: 8000,
    rolldownOptions: {
      input: mode === 'diagrams' ? 'src/export-diagrams.ts' : 'src/export-text.ts',
      output: {
        format: 'iife',
        inlineDynamicImports: true,
        entryFileNames: mode === 'diagrams' ? 'export/export-diagrams.js' : 'export/export-text.js',
        assetFileNames: (asset) =>
          asset.names.some((name) => name.endsWith('.css')) ? 'export/export.css' : 'fonts/[name]-[hash][extname]',
      },
    },
  },
}));
