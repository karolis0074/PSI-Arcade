import React from 'react';
import { createRoot } from 'react-dom/client';
import App from './App.jsx';
import { AuthProvider } from './auth.jsx';
import { AvatarProvider } from './components/Avatar.jsx';
import { ToastProvider } from './components/Toast.jsx';
import './styles.css';

createRoot(document.getElementById('root')).render(
  <React.StrictMode>
    <ToastProvider>
      <AuthProvider>
        <AvatarProvider>
          <App />
        </AvatarProvider>
      </AuthProvider>
    </ToastProvider>
  </React.StrictMode>
);
