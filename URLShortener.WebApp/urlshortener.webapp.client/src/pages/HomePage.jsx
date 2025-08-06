// src/pages/HomePage.jsx
import React, { useState } from 'react';
import { apiService } from '../services/api';
import { useAuth } from '../contexts/AuthContext';
import { AuthModal } from '../components/AuthModal';

export const HomePage = () => {
    console.log("HomePage component rendered");
    const { user, isAuthenticated, setUrlsChanged } = useAuth();
    const [url, setUrl] = useState('');
    const [customCode, setCustomCode] = useState('');
    const [title, setTitle] = useState('');
    const [expiresAt, setExpiresAt] = useState('');
    const [shortUrl, setShortUrl] = useState(null);
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState('');
    const [copied, setCopied] = useState(false);
    const [showAuthModal, setShowAuthModal] = useState(false);
    const [codeAvailable, setCodeAvailable] = useState(null);
    const [checkingCode, setCheckingCode] = useState(false);

    const checkCodeAvailability = async (code) => {
        if (!code) {
            setCodeAvailable(null);
            return;
        }
        
        setCheckingCode(true);
        try {
            const response = await apiService.checkShortCodeAvailability(code);
            setCodeAvailable(response.data.data);
        } catch (error) {
            console.error('Error checking code availability:', error);
            setCodeAvailable(null);
        } finally {
            setCheckingCode(false);
        }
    };

    const handleCustomCodeChange = (e) => {
        const value = e.target.value.replace(/[^a-zA-Z0-9-_]/g, '');
        setCustomCode(value);
        
        // Debounce the availability check
        if (value) {
            setTimeout(() => checkCodeAvailability(value), 500);
        } else {
            setCodeAvailable(null);
        }
    };

    const handleSubmit = async (e) => {
        console.log("handleSubmit called");
        e.preventDefault();
        if (!url) return;
        
        // Check if custom code is available
        if (customCode && codeAvailable === false) {
            setError('Custom code is not available. Please choose a different one.');
            return;
        }
        
        setLoading(true);
        setError('');
        setShortUrl(null);
        try {
            // Validate URL
            new URL(url);
            const request = {
                originalUrl: url,
                customShortCode: customCode || undefined,
                title: title || undefined,
                expiresAt: expiresAt ? new Date(expiresAt).toISOString() : undefined,
                userId: isAuthenticated ? user?.id : undefined
            };
            console.log("Making request to /api/urls with ", request);
            const response = await apiService.createShortUrl(request);
            console.log("API Response received:", response);
            // Extract the actual UrlResponse data from the ApiResponse wrapper
            setShortUrl(response.data.data);
            setUrlsChanged(true);
            setUrl('');
            setCustomCode('');
            setTitle('');
            setExpiresAt('');
            setCodeAvailable(null);
        } catch (err) {
            console.error("Error in handleSubmit:", err);
            if (err.name === 'TypeError') {
                setError('Please enter a valid URL (include http:// or https://)');
            } else {
                setError(err.response?.data?.message || 'Failed to create short URL');
            }
        } finally {
            setLoading(false);
        }
    };

    const copyToClipboard = async () => {
        if (shortUrl) {
            await navigator.clipboard.writeText(shortUrl.shortUrl);
            setCopied(true);
            setTimeout(() => setCopied(false), 2000);
        }
    };

    const openUrl = () => {
        if (shortUrl) {
            window.open(shortUrl.shortUrl, '_blank');
        }
    };

    return (
        <div style={{
            minHeight: '100vh',
            backgroundColor: '#000000',
            color: '#ffffff',
            margin: 0,
            padding: 0,
            width: '100vw',
            position: 'relative',
            overflow: 'hidden'
        }}>
            {/* Header Navigation - Enhanced */}
            <header style={{ borderBottom: '1px solid #374151', backgroundColor: 'rgba(17, 24, 39, 0.5)', backdropFilter: 'blur(4px)' }}>
                <div style={{ maxWidth: '1280px', margin: '0 auto', padding: '16px 24px' }}>
                    <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
                        <div style={{ display: 'flex', alignItems: 'center' }}>
                            <div style={{ width: '32px', height: '32px', marginRight: '12px', display: 'flex', alignItems: 'center', justifyContent: 'center', color: '#eab308', fontSize: '24px' }}>
                                🔗
                            </div>
                            <h1 style={{ fontSize: '24px', fontWeight: 'bold', color: '#ffffff', margin: 0 }}>URL SHORTENER</h1>
                        </div>
                        
                        <div style={{ display: 'flex', alignItems: 'center', gap: '16px' }}>
                            {isAuthenticated ? (
                                <>
                                    <span style={{ color: '#d1d5db', fontSize: '14px' }}>
                                        Welcome, {user?.name}
                                    </span>
                                    <a
                                        href="/dashboard"
                                        style={{
                                            backgroundColor: '#eab308',
                                            color: '#000000',
                                            padding: '8px 16px',
                                            borderRadius: '6px',
                                            textDecoration: 'none',
                                            fontSize: '14px',
                                            fontWeight: '600'
                                        }}
                                    >
                                        Dashboard
                                    </a>
                                </>
                            ) : (
                                <button
                                    onClick={() => setShowAuthModal(true)}
                                    style={{
                                        backgroundColor: '#eab308',
                                        color: '#000000',
                                        padding: '8px 16px',
                                        borderRadius: '6px',
                                        border: 'none',
                                        fontSize: '14px',
                                        fontWeight: '600',
                                        cursor: 'pointer'
                                    }}
                                >
                                    Sign In
                                </button>
                            )}
                        </div>
                    </div>
                </div>
            </header>

            {/* Main Content - Split Screen Layout */}
            <div style={{ minHeight: 'calc(100vh - 80px)', display: 'flex', flexDirection: 'row' }}>
                {/* Left Side - URL Shortener Form */}
                <div style={{ width: '50%', backgroundColor: '#111827', display: 'flex', alignItems: 'center', justifyContent: 'center', padding: '32px' }}>
                    <div style={{ width: '100%', maxWidth: '448px' }}>
                        <div style={{ backgroundColor: '#1f2937', borderRadius: '16px', padding: '32px', border: '1px solid #374151', boxShadow: '0 25px 50px -12px rgba(0, 0, 0, 0.25)' }}>
                            <div style={{ display: 'flex', alignItems: 'center', marginBottom: '32px' }}>
                                <div style={{ width: '24px', height: '24px', marginRight: '12px', color: '#eab308', display: 'flex', alignItems: 'center', justifyContent: 'center', fontSize: '20px' }}>
                                    🔗
                                </div>
                                <h2 style={{ fontSize: '24px', fontWeight: 'bold', color: '#ffffff', margin: 0 }}>Shorten a long URL</h2>
                            </div>

                            <form onSubmit={handleSubmit} style={{ display: 'flex', flexDirection: 'column', gap: '24px' }}>
                                {/* URL Input */}
                                <div>
                                    <label style={{ display: 'block', color: '#d1d5db', marginBottom: '8px', fontSize: '14px', fontWeight: '600' }}>
                                        Long URL *
                                    </label>
                                    <input
                                        type="url"
                                        value={url}
                                        onChange={(e) => setUrl(e.target.value)}
                                        placeholder="https://example.com/very-long-url"
                                        style={{
                                            width: '100%',
                                            padding: '16px',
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
                                        required
                                    />
                                </div>

                                {/* Title Input */}
                                <div>
                                    <label style={{ display: 'block', color: '#d1d5db', marginBottom: '8px', fontSize: '14px', fontWeight: '600' }}>
                                        Title (Optional)
                                    </label>
                                    <input
                                        type="text"
                                        value={title}
                                        onChange={(e) => setTitle(e.target.value)}
                                        placeholder="Give your URL a descriptive title"
                                        style={{
                                            width: '100%',
                                            padding: '12px',
                                            backgroundColor: '#374151',
                                            border: '1px solid #4b5563',
                                            borderRadius: '8px',
                                            color: '#ffffff',
                                            fontSize: '14px',
                                            outline: 'none',
                                            boxSizing: 'border-box'
                                        }}
                                        onFocus={(e) => e.target.style.borderColor = '#eab308'}
                                        onBlur={(e) => e.target.style.borderColor = '#4b5563'}
                                        maxLength={100}
                                    />
                                </div>

                                {/* Advanced Options */}
                                <div style={{ borderTop: '1px solid #4b5563', paddingTop: '24px' }}>
                                    <div style={{ display: 'flex', alignItems: 'center', marginBottom: '20px' }}>
                                        <div style={{ width: '20px', height: '20px', marginRight: '8px', color: '#eab308', display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
                                            ✨
                                        </div>
                                        <span style={{ fontWeight: '600', color: '#eab308' }}>Advanced Options</span>
                                    </div>

                                    {/* Custom Code */}
                                    <div style={{ marginBottom: '20px' }}>
                                        <label style={{ display: 'block', color: '#d1d5db', marginBottom: '8px', fontSize: '14px', fontWeight: '600' }}>
                                            Custom Short Code (Optional)
                                        </label>
                                        <div style={{ display: 'flex', borderRadius: '8px', overflow: 'hidden', position: 'relative' }}>
                                            <span style={{
                                                display: 'flex',
                                                alignItems: 'center',
                                                padding: '12px',
                                                backgroundColor: '#374151',
                                                border: '1px solid #4b5563',
                                                borderRight: 'none',
                                                color: '#d1d5db',
                                                fontSize: '14px',
                                                fontFamily: 'monospace'
                                            }}>
                                                localhost:5280/
                                            </span>
                                            <input
                                                type="text"
                                                value={customCode}
                                                onChange={handleCustomCodeChange}
                                                placeholder="my-custom-link"
                                                style={{
                                                    flex: 1,
                                                    padding: '12px',
                                                    backgroundColor: '#374151',
                                                    border: `1px solid ${
                                                        customCode && codeAvailable !== null
                                                            ? codeAvailable ? '#10b981' : '#ef4444'
                                                            : '#4b5563'
                                                    }`,
                                                    color: '#ffffff',
                                                    outline: 'none',
                                                    boxSizing: 'border-box',
                                                    fontSize: '14px'
                                                }}
                                                onFocus={(e) => e.target.style.borderColor = '#eab308'}
                                                onBlur={(e) => e.target.style.borderColor = '#4b5563'}
                                                maxLength={20}
                                            />
                                            {customCode && (
                                                <div style={{
                                                    position: 'absolute',
                                                    right: '12px',
                                                    top: '50%',
                                                    transform: 'translateY(-50%)',
                                                    fontSize: '12px'
                                                }}>
                                                    {checkingCode ? (
                                                        <span style={{ color: '#eab308' }}>Checking...</span>
                                                    ) : codeAvailable !== null ? (
                                                        <span style={{ color: codeAvailable ? '#10b981' : '#ef4444' }}>
                                                            {codeAvailable ? '✓ Available' : '✗ Taken'}
                                                        </span>
                                                    ) : null}
                                                </div>
                                            )}
                                        </div>
                                    </div>

                                    {/* Expiration Date */}
                                    {isAuthenticated && (
                                        <div>
                                            <label style={{ display: 'block', color: '#d1d5db', marginBottom: '8px', fontSize: '14px', fontWeight: '600' }}>
                                                Expiration Date (Optional)
                                            </label>
                                            <input
                                                type="date"
                                                value={expiresAt}
                                                onChange={(e) => setExpiresAt(e.target.value)}
                                                min={new Date().toISOString().split('T')[0]}
                                                style={{
                                                    padding: '12px',
                                                    backgroundColor: '#374151',
                                                    border: '1px solid #4b5563',
                                                    borderRadius: '8px',
                                                    color: '#ffffff',
                                                    fontSize: '14px',
                                                    outline: 'none'
                                                }}
                                                onFocus={(e) => e.target.style.borderColor = '#eab308'}
                                                onBlur={(e) => e.target.style.borderColor = '#4b5563'}
                                            />
                                        </div>
                                    )}
                                </div>

                                {error && (
                                    <div style={{ backgroundColor: 'rgba(153, 27, 27, 0.3)', border: '1px solid #dc2626', borderRadius: '8px', padding: '16px' }}>
                                        <p style={{ color: '#fca5a5', fontSize: '14px', margin: 0 }}>{error}</p>
                                    </div>
                                )}

                                {/* Submit Button */}
                                <button
                                    type="submit"
                                    disabled={loading || !url}
                                    style={{
                                        width: '100%',
                                        backgroundColor: loading || !url ? '#4b5563' : '#eab308',
                                        color: '#000000',
                                        fontWeight: 'bold',
                                        padding: '16px 24px',
                                        borderRadius: '8px',
                                        border: 'none',
                                        fontSize: '18px',
                                        display: 'flex',
                                        alignItems: 'center',
                                        justifyContent: 'center',
                                        cursor: loading || !url ? 'not-allowed' : 'pointer',
                                        transition: 'background-color 0.2s'
                                    }}
                                    onMouseOver={(e) => {
                                        if (!loading && url) e.target.style.backgroundColor = '#fbbf24';
                                    }}
                                    onMouseOut={(e) => {
                                        if (!loading && url) e.target.style.backgroundColor = '#eab308';
                                    }}
                                >
                                    {loading ? (
                                        <>
                                            <div style={{
                                                width: '20px',
                                                height: '20px',
                                                border: '2px solid #000000',
                                                borderTop: '2px solid transparent',
                                                borderRadius: '50%',
                                                marginRight: '12px',
                                                animation: 'spin 1s linear infinite'
                                            }}></div>
                                            Shortening...
                                        </>
                                    ) : (
                                        <>
                                            Shorten URL
                                            <div style={{ width: '20px', height: '20px', marginLeft: '8px', display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
                                                →
                                            </div>
                                        </>
                                    )}
                                </button>
                            </form>

                            {/* Success Result */}
                            {shortUrl && (
                                <div style={{ marginTop: '32px', padding: '24px', backgroundColor: 'rgba(6, 78, 59, 0.3)', border: '1px solid #059669', borderRadius: '8px' }}>
                                    <h3 style={{ fontWeight: 'bold', color: '#34d399', marginBottom: '16px', fontSize: '18px', margin: '0 0 16px 0' }}>
                                        ✨ Your shortened URL is ready!
                                    </h3>
                                    
                                    {/* Title Display */}
                                    {shortUrl.title && (
                                        <div style={{ marginBottom: '12px' }}>
                                            <h4 style={{ color: '#ffffff', fontSize: '16px', fontWeight: '600', margin: 0 }}>
                                                {shortUrl.title}
                                            </h4>
                                        </div>
                                    )}
                                    
                                    <div style={{ backgroundColor: '#374151', borderRadius: '8px', padding: '16px', marginBottom: '16px' }}>
                                        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: '12px' }}>
                                            <a
                                                href={shortUrl.shortUrl}
                                                target="_blank"
                                                rel="noopener noreferrer"
                                                style={{ color: '#fbbf24', fontFamily: 'monospace', wordBreak: 'break-all', fontSize: '18px', fontWeight: '600', textDecoration: 'none' }}
                                                onMouseOver={(e) => e.target.style.color = '#fde047'}
                                                onMouseOut={(e) => e.target.style.color = '#fbbf24'}
                                            >
                                                {shortUrl.shortUrl}
                                            </a>
                                            <div style={{ display: 'flex', gap: '8px', flexShrink: 0 }}>
                                                <button
                                                    onClick={copyToClipboard}
                                                    style={{
                                                        display: 'flex',
                                                        alignItems: 'center',
                                                        padding: '8px 12px',
                                                        backgroundColor: '#eab308',
                                                        color: '#000000',
                                                        fontSize: '14px',
                                                        fontWeight: '600',
                                                        borderRadius: '4px',
                                                        border: 'none',
                                                        cursor: 'pointer',
                                                        transition: 'background-color 0.2s'
                                                    }}
                                                    onMouseOver={(e) => e.target.style.backgroundColor = '#fbbf24'}
                                                    onMouseOut={(e) => e.target.style.backgroundColor = '#eab308'}
                                                >
                                                    <div style={{ width: '16px', height: '16px', marginRight: '4px', display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
                                                        📋
                                                    </div>
                                                    {copied ? 'Copied!' : 'Copy'}
                                                </button>
                                                <button
                                                    onClick={openUrl}
                                                    style={{
                                                        display: 'flex',
                                                        alignItems: 'center',
                                                        padding: '8px 12px',
                                                        backgroundColor: '#4b5563',
                                                        color: '#ffffff',
                                                        fontSize: '14px',
                                                        fontWeight: '600',
                                                        borderRadius: '4px',
                                                        border: 'none',
                                                        cursor: 'pointer',
                                                        transition: 'background-color 0.2s'
                                                    }}
                                                    onMouseOver={(e) => e.target.style.backgroundColor = '#6b7280'}
                                                    onMouseOut={(e) => e.target.style.backgroundColor = '#4b5563'}
                                                >
                                                    <div style={{ width: '16px', height: '16px', marginRight: '4px', display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
                                                        🔗
                                                    </div>
                                                    Visit
                                                </button>
                                            </div>
                                        </div>
                                    </div>

                                    {/* Enhanced Stats */}
                                    <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(120px, 1fr))', gap: '12px', fontSize: '14px', color: '#d1d5db' }}>
                                        <div>
                                            <span style={{ color: '#9ca3af' }}>Clicks:</span> <span style={{ fontWeight: '600', color: '#ffffff' }}>{shortUrl.clickCount}</span>
                                        </div>
                                        <div>
                                            <span style={{ color: '#9ca3af' }}>Code:</span> <span style={{ fontWeight: '600', color: '#fbbf24' }}>{shortUrl.shortCode}</span>
                                        </div>
                                        <div>
                                            <span style={{ color: '#9ca3af' }}>Created:</span> <span style={{ fontWeight: '600', color: '#ffffff' }}>{new Date(shortUrl.createdAt).toLocaleDateString()}</span>
                                        </div>
                                        {shortUrl.expiresAt && (
                                            <div>
                                                <span style={{ color: '#9ca3af' }}>Expires:</span> <span style={{ fontWeight: '600', color: '#ffffff' }}>{new Date(shortUrl.expiresAt).toLocaleDateString()}</span>
                                            </div>
                                        )}
                                        {isAuthenticated && (
                                            <div style={{ gridColumn: '1 / -1', marginTop: '8px' }}>
                                                <a
                                                    href="/dashboard"
                                                    style={{
                                                        color: '#eab308',
                                                        textDecoration: 'none',
                                                        fontSize: '14px',
                                                        fontWeight: '600'
                                                    }}
                                                >
                                                    → View all your URLs in Dashboard
                                                </a>
                                            </div>
                                        )}
                                    </div>
                                </div>
                            )}

                            {/* Footer Text */}
                            <p style={{ fontSize: '12px', color: '#9ca3af', marginTop: '24px', textAlign: 'center', lineHeight: '1.5', margin: '24px 0 0 0' }}>
                                Free URL shortening service. Create shortened links quickly and easily.
                            </p>
                        </div>
                    </div>
                </div>

                {/* Right Side - Marketing Content */}
                <div style={{ width: '50%', backgroundColor: '#000000', display: 'flex', alignItems: 'center', justifyContent: 'center', padding: '32px' }}>
                    <div style={{ width: '100%', maxWidth: '512px' }}>
                        <div style={{ marginBottom: '32px' }}>
                            <h1 style={{
                                fontSize: '48px',
                                fontWeight: 'bold',
                                marginBottom: '24px',
                                background: 'linear-gradient(to right, #fbbf24, #eab308)',
                                WebkitBackgroundClip: 'text',
                                WebkitTextFillColor: 'transparent',
                                backgroundClip: 'text',
                                margin: '0 0 24px 0',
                                lineHeight: '1.1'
                            }}>
                                Simple URL Shortener
                            </h1>
                            <p style={{ fontSize: '24px', marginBottom: '32px', color: '#d1d5db', lineHeight: '1.6', margin: '0 0 32px 0' }}>
                                Create shorter URLs instantly and track their performance.
                            </p>
                        </div>

                        <div style={{ marginBottom: '48px' }}>
                            <p style={{ fontSize: '18px', color: '#d1d5db', lineHeight: '1.6', marginBottom: '32px', margin: '0 0 32px 0' }}>
                                Transform long, complex URLs into short, manageable links.
                                Perfect for social media, email campaigns, and sharing content
                                with clean, professional-looking URLs.
                            </p>
                        </div>

                        <div>
                            <p style={{ fontSize: '20px', fontWeight: 'bold', marginBottom: '32px', color: '#eab308', margin: '0 0 32px 0' }}>Key Features:</p>
                            <div style={{ display: 'grid', gap: '24px' }}>
                                <div style={{ display: 'flex', alignItems: 'flex-start', padding: '16px', backgroundColor: 'rgba(17, 24, 39, 0.5)', borderRadius: '8px', border: '1px solid #1f2937' }}>
                                    <div style={{ width: '24px', height: '24px', marginRight: '16px', marginTop: '4px', color: '#eab308', display: 'flex', alignItems: 'center', justifyContent: 'center', fontSize: '20px', flexShrink: 0 }}>
                                        📊
                                    </div>
                                    <div>
                                        <h3 style={{ fontWeight: 'bold', color: '#ffffff', fontSize: '18px', margin: '0 0 4px 0' }}>Click Tracking</h3>
                                        <p style={{ color: '#9ca3af', margin: 0 }}>Monitor how many times your links are clicked</p>
                                    </div>
                                </div>
                                <div style={{ display: 'flex', alignItems: 'flex-start', padding: '16px', backgroundColor: 'rgba(17, 24, 39, 0.5)', borderRadius: '8px', border: '1px solid #1f2937' }}>
                                    <div style={{ width: '24px', height: '24px', marginRight: '16px', marginTop: '4px', color: '#eab308', display: 'flex', alignItems: 'center', justifyContent: 'center', fontSize: '20px', flexShrink: 0 }}>
                                        ✨
                                    </div>
                                    <div>
                                        <h3 style={{ fontWeight: 'bold', color: '#ffffff', fontSize: '18px', margin: '0 0 4px 0' }}>Custom Aliases</h3>
                                        <p style={{ color: '#9ca3af', margin: 0 }}>Create memorable, branded short links</p>
                                    </div>
                                </div>
                                <div style={{ display: 'flex', alignItems: 'flex-start', padding: '16px', backgroundColor: 'rgba(17, 24, 39, 0.5)', borderRadius: '8px', border: '1px solid #1f2937' }}>
                                    <div style={{ width: '24px', height: '24px', marginRight: '16px', marginTop: '4px', color: '#eab308', display: 'flex', alignItems: 'center', justifyContent: 'center', fontSize: '20px', flexShrink: 0 }}>
                                        🌐
                                    </div>
                                    <div>
                                        <h3 style={{ fontWeight: 'bold', color: '#ffffff', fontSize: '18px', margin: '0 0 4px 0' }}>Universal Access</h3>
                                        <p style={{ color: '#9ca3af', margin: 0 }}>Works with any website or online content</p>
                                    </div>
                                </div>
                                <div style={{ display: 'flex', alignItems: 'flex-start', padding: '16px', backgroundColor: 'rgba(17, 24, 39, 0.5)', borderRadius: '8px', border: '1px solid #1f2937' }}>
                                    <div style={{ width: '24px', height: '24px', marginRight: '16px', marginTop: '4px', color: '#eab308', display: 'flex', alignItems: 'center', justifyContent: 'center', fontSize: '20px', flexShrink: 0 }}>
                                        🛡️
                                    </div>
                                    <div>
                                        <h3 style={{ fontWeight: 'bold', color: '#ffffff', fontSize: '18px', margin: '0 0 4px 0' }}>Secure & Reliable</h3>
                                        <p style={{ color: '#9ca3af', margin: 0 }}>Fast, secure URL redirection service</p>
                                    </div>
                                </div>
                            </div>
                        </div>
                    </div>
                </div>
            </div>

            {/* Auth Modal */}
            <AuthModal 
                isOpen={showAuthModal} 
                onClose={() => setShowAuthModal(false)} 
                initialMode="login"
            />

            <style>{`
                * {
                    margin: 0;
                    padding: 0;
                    box-sizing: border-box;
                }
                
                html, body {
                    margin: 0;
                    padding: 0;
                    width: 100%;
                    height: 100%;
                    overflow-x: hidden;
                }
                
                #root {
                    margin: 0;
                    padding: 0;
                    width: 100%;
                    height: 100%;
                }
                
                @keyframes spin {
                    0% { transform: rotate(0deg); }
                    100% { transform: rotate(360deg); }
                }
            `}</style>
        </div>
    );
};