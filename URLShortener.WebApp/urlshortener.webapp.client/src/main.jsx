// src/main.jsx
import React from 'react';
import { createRoot } from 'react-dom/client';
import './index.css';
import App from './App.jsx';

// It's good practice to check if the element exists
const rootElement = document.getElementById('root');
if (rootElement) {
    createRoot(rootElement).render(
        // Removed StrictMode for now to simplify debugging potential double-rendering issues
        // <React.StrictMode>
            <App />
        // </React.StrictMode>
    );
} else {
    console.error("Failed to find the root element with ID 'root' in index.html");
}