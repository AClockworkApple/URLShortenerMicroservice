// src/App.jsx
import React from 'react';
import { BrowserRouter as Router, Routes, Route } from 'react-router-dom';
import { AuthProvider } from './contexts/AuthContext';
import { ProtectedRoute } from './components/ProtectedRoute';
import { HomePage } from './pages/HomePage';
import { DashboardPage } from './pages/DashboardPage';
import { StatsPage } from './pages/StatsPage';
import { HealthPage } from './pages/HealthPage';
import './App.css';

function App() {
    console.log("App component rendered");
    return (
        <AuthProvider>
            <Router>
                <div style={{ margin: 0, padding: 0, width: '100%', height: '100%' }}>
                    <Routes>
                        <Route path="/" element={<HomePage />} />
                        <Route path="/dashboard" element={
                            <ProtectedRoute>
                                <DashboardPage />
                            </ProtectedRoute>
                        } />
                        <Route path="/stats" element={<StatsPage />} />
                        <Route path="/health" element={<HealthPage />} />
                    </Routes>
                </div>
            </Router>
        </AuthProvider>
    );
}

export default App;