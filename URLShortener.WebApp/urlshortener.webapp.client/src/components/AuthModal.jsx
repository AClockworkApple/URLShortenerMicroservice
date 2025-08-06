import React, { useState } from 'react';
import { useAuth } from '../contexts/AuthContext';
import { apiService } from '../services/api';

export const AuthModal = ({ isOpen, onClose, initialMode = 'login' }) => {
    const [mode, setMode] = useState(initialMode); // 'login' or 'register'
    const [formData, setFormData] = useState({
        name: '',
        email: '',
        password: '',
        confirmPassword: ''
    });
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState('');
    const [emailAvailable, setEmailAvailable] = useState(null);
    const [checkingEmail, setCheckingEmail] = useState(false);

    const { login, register } = useAuth();

    if (!isOpen) return null;

    const handleInputChange = (e) => {
        const { name, value } = e.target;
        setFormData(prev => ({ ...prev, [name]: value }));
        setError('');

        // Check email availability for registration
        if (name === 'email' && mode === 'register' && value.includes('@')) {
            checkEmailAvailability(value);
        }
    };

    const checkEmailAvailability = async (email) => {
        setCheckingEmail(true);
        try {
            const response = await apiService.checkEmailAvailability(email);
            setEmailAvailable(response.data.data);
        } catch (error) {
            console.error('Error checking email:', error);
        } finally {
            setCheckingEmail(false);
        }
    };

    const handleSubmit = async (e) => {
        e.preventDefault();
        setLoading(true);
        setError('');

        try {
            if (mode === 'register') {
                if (formData.password !== formData.confirmPassword) {
                    setError('Passwords do not match');
                    setLoading(false);
                    return;
                }
                if (!emailAvailable) {
                    setError('Email is already taken');
                    setLoading(false);
                    return;
                }

                const result = await register(formData.name, formData.email, formData.password, formData.confirmPassword);
                if (result.success) {
                    onClose();
                } else {
                    setError(result.error);
                }
            } else {
                const result = await login(formData.email, formData.password);
                if (result.success) {
                    onClose();
                } else {
                    setError(result.error);
                }
            }
        } catch (error) {
            setError('An unexpected error occurred');
        } finally {
            setLoading(false);
        }
    };

    const switchMode = () => {
        setMode(mode === 'login' ? 'register' : 'login');
        setFormData({ name: '', email: '', password: '', confirmPassword: '' });
        setError('');
        setEmailAvailable(null);
    };

    return (
        <div style={{
            position: 'fixed',
            top: 0,
            left: 0,
            right: 0,
            bottom: 0,
            backgroundColor: 'rgba(0, 0, 0, 0.8)',
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'center',
            zIndex: 1000
        }}>
            <div style={{
                backgroundColor: '#1f2937',
                borderRadius: '16px',
                padding: '32px',
                width: '100%',
                maxWidth: '400px',
                margin: '20px',
                border: '1px solid #374151',
                boxShadow: '0 25px 50px -12px rgba(0, 0, 0, 0.5)'
            }}>
                {/* Header */}
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '24px' }}>
                    <h2 style={{ fontSize: '24px', fontWeight: 'bold', color: '#ffffff', margin: 0 }}>
                        {mode === 'login' ? 'Sign In' : 'Create Account'}
                    </h2>
                    <button
                        onClick={onClose}
                        style={{
                            backgroundColor: 'transparent',
                            border: 'none',
                            color: '#9ca3af',
                            fontSize: '24px',
                            cursor: 'pointer',
                            padding: '4px'
                        }}
                    >
                        ×
                    </button>
                </div>

                {/* Form */}
                <form onSubmit={handleSubmit} style={{ display: 'flex', flexDirection: 'column', gap: '20px' }}>
                    {mode === 'register' && (
                        <div>
                            <label style={{ display: 'block', color: '#d1d5db', marginBottom: '8px', fontSize: '14px' }}>
                                Full Name
                            </label>
                            <input
                                type="text"
                                name="name"
                                value={formData.name}
                                onChange={handleInputChange}
                                required
                                style={{
                                    width: '100%',
                                    padding: '12px',
                                    backgroundColor: '#374151',
                                    border: '1px solid #4b5563',
                                    borderRadius: '8px',
                                    color: '#ffffff',
                                    fontSize: '16px',
                                    outline: 'none',
                                    boxSizing: 'border-box'
                                }}
                                onFocus={(e) => e.target.style.borderColor = '#eab308'}
                                onBlur={(e) => e.target.style.borderColor = '#4b5563'}
                            />
                        </div>
                    )}

                    <div>
                        <label style={{ display: 'block', color: '#d1d5db', marginBottom: '8px', fontSize: '14px' }}>
                            Email Address
                        </label>
                        <div style={{ position: 'relative' }}>
                            <input
                                type="email"
                                name="email"
                                value={formData.email}
                                onChange={handleInputChange}
                                required
                                style={{
                                    width: '100%',
                                    padding: '12px',
                                    backgroundColor: '#374151',
                                    border: `1px solid ${
                                        mode === 'register' && formData.email && emailAvailable !== null
                                            ? emailAvailable ? '#10b981' : '#ef4444'
                                            : '#4b5563'
                                    }`,
                                    borderRadius: '8px',
                                    color: '#ffffff',
                                    fontSize: '16px',
                                    outline: 'none',
                                    boxSizing: 'border-box'
                                }}
                                onFocus={(e) => e.target.style.borderColor = '#eab308'}
                                onBlur={(e) => e.target.style.borderColor = '#4b5563'}
                            />
                            {mode === 'register' && formData.email && (
                                <div style={{
                                    position: 'absolute',
                                    right: '12px',
                                    top: '50%',
                                    transform: 'translateY(-50%)',
                                    fontSize: '12px'
                                }}>
                                    {checkingEmail ? (
                                        <span style={{ color: '#eab308' }}>Checking...</span>
                                    ) : emailAvailable !== null ? (
                                        <span style={{ color: emailAvailable ? '#10b981' : '#ef4444' }}>
                                            {emailAvailable ? '✓ Available' : '✗ Taken'}
                                        </span>
                                    ) : null}
                                </div>
                            )}
                        </div>
                    </div>

                    <div>
                        <label style={{ display: 'block', color: '#d1d5db', marginBottom: '8px', fontSize: '14px' }}>
                            Password
                        </label>
                        <input
                            type="password"
                            name="password"
                            value={formData.password}
                            onChange={handleInputChange}
                            required
                            minLength={6}
                            style={{
                                width: '100%',
                                padding: '12px',
                                backgroundColor: '#374151',
                                border: '1px solid #4b5563',
                                borderRadius: '8px',
                                color: '#ffffff',
                                fontSize: '16px',
                                outline: 'none',
                                boxSizing: 'border-box'
                            }}
                            onFocus={(e) => e.target.style.borderColor = '#eab308'}
                            onBlur={(e) => e.target.style.borderColor = '#4b5563'}
                        />
                    </div>

                    {mode === 'register' && (
                        <div>
                            <label style={{ display: 'block', color: '#d1d5db', marginBottom: '8px', fontSize: '14px' }}>
                                Confirm Password
                            </label>
                            <input
                                type="password"
                                name="confirmPassword"
                                value={formData.confirmPassword}
                                onChange={handleInputChange}
                                required
                                style={{
                                    width: '100%',
                                    padding: '12px',
                                    backgroundColor: '#374151',
                                    border: `1px solid ${
                                        formData.confirmPassword && formData.password !== formData.confirmPassword
                                            ? '#ef4444' : '#4b5563'
                                    }`,
                                    borderRadius: '8px',
                                    color: '#ffffff',
                                    fontSize: '16px',
                                    outline: 'none',
                                    boxSizing: 'border-box'
                                }}
                                onFocus={(e) => e.target.style.borderColor = '#eab308'}
                                onBlur={(e) => e.target.style.borderColor = '#4b5563'}
                            />
                            {formData.confirmPassword && formData.password !== formData.confirmPassword && (
                                <p style={{ color: '#ef4444', fontSize: '12px', marginTop: '4px', margin: '4px 0 0 0' }}>
                                    Passwords do not match
                                </p>
                            )}
                        </div>
                    )}

                    {error && (
                        <div style={{
                            backgroundColor: 'rgba(153, 27, 27, 0.3)',
                            border: '1px solid #dc2626',
                            borderRadius: '8px',
                            padding: '12px'
                        }}>
                            <p style={{ color: '#fca5a5', fontSize: '14px', margin: 0 }}>{error}</p>
                        </div>
                    )}

                    <button
                        type="submit"
                        disabled={loading}
                        style={{
                            width: '100%',
                            backgroundColor: loading ? '#4b5563' : '#eab308',
                            color: '#000000',
                            fontWeight: 'bold',
                            padding: '12px',
                            borderRadius: '8px',
                            border: 'none',
                            fontSize: '16px',
                            cursor: loading ? 'not-allowed' : 'pointer',
                            transition: 'background-color 0.2s'
                        }}
                    >
                        {loading ? 'Please wait...' : (mode === 'login' ? 'Sign In' : 'Create Account')}
                    </button>
                </form>

                {/* Switch Mode */}
                <div style={{ textAlign: 'center', marginTop: '20px' }}>
                    <p style={{ color: '#9ca3af', fontSize: '14px', margin: '0 0 8px 0' }}>
                        {mode === 'login' ? "Don't have an account?" : "Already have an account?"}
                    </p>
                    <button
                        onClick={switchMode}
                        style={{
                            backgroundColor: 'transparent',
                            border: 'none',
                            color: '#eab308',
                            fontSize: '14px',
                            fontWeight: '600',
                            cursor: 'pointer',
                            textDecoration: 'underline'
                        }}
                    >
                        {mode === 'login' ? 'Create Account' : 'Sign In'}
                    </button>
                </div>
            </div>
        </div>
    );
};