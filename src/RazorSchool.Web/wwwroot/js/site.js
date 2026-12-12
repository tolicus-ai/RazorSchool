// Shared JavaScript for every page.

// Syntax highlighting for the <source-view> blocks and code samples (highlight.js, restored by LibMan).
document.addEventListener("DOMContentLoaded", () => {
    if (window.hljs) {
        document.querySelectorAll("pre code").forEach(block => window.hljs.highlightElement(block));
    }
});
