import React, { useState, useEffect } from 'react';
import { useAuth } from '../contexts/AuthContext';
import { apiService } from '../services/api';

export const DashboardPage = () => {
    const { user, logout, urlsChanged, setUrlsChanged } = useAuth();
    const [urls, setUrls] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState('');
    const [editingUrl, setEditingUrl] = useState(null);
    const [editForm, setEditForm] = useState({ title: '', expiresAt: '' });

    useEffect(() => {
        if (user) {
            fetchUserUrls();
            if (urlsChanged) setUrlsChanged(false);
        }
    }, [user, urlsChanged]);

    const fetchUserUrls = async () => {
        try {
            setLoading(true);
            const response = await apiService.getUserUrls(user.id);
            setUrls(response.data.data);
        } catch (error) {
            console.error('Error fetching URLs:', error);
            setError('Failed to load your URLs');
        } finally {
            setLoading(false);
        }
    };

    const handleDeleteUrl = async (urlId) => {
        if (!confirm('Are you sure you want to delete this URL?')) return;

        try {
            await apiService.deleteUrl(urlId, user.id);
            setUrls(urls.filter(url => url.id !== urlId));
        } catch (error) {
            console.error('Error deleting URL:', error);
            alert('Failed to delete URL');
        }
    };

    const handleEditUrl = (url) => {
        setEditingUrl(url.id);
        setEditForm({
            title: url.title || '',
            expiresAt: url.expiresAt ? new Date(url.expiresAt).toISOString().split('T')[0] : ''
        });
    };

    const handleUpdateUrl = async (urlId) => {
        try {
            const updateData = {
                title: editForm.title,
                expiresAt: editForm.expiresAt ? new Date(editForm.expiresAt).toISOString() : null
            };

            const response = await apiService.updateUrl(urlId, updateData);
            const updatedUrl = response.data.data;

            setUrls(urls.map(url => url.id === urlId ? updatedUrl : url));
            setEditingUrl(null);
        } catch (error) {
            console.error('Error updating URL:', error);
            alert('Failed to update URL');
        }
    };

    const copyToClipboard = async (text) => {
        try {
            await navigator.clipboard.writeText(text);
            // You could add a toast notification here
        } catch (error) {
            console.error('Failed to copy:', error);
        }
    };

    const formatDate = (dateString) => {
        return new Date(dateString).toLocaleDateString('en-US', {
            year: 'numeric',
            month: 'short',
            day: 'numeric'
        });
    };

    return (
        <div style={{
            minHeight: '100vh',
            backgroundColor: '#000000',
            color: '#ffffff',
            padding: '20px'
        }}>
            <div style={{ maxWidth: '1200px', margin: '0 auto' }}>
                {/* Header */}
                <div style={{
                    display: 'flex',
                    justifyContent: 'space-between',
                    alignItems: 'center',
                    marginBottom: '32px',
                    padding: '20px',
                    backgroundColor: '#1f2937',
                    borderRadius: '12px',
                    border: '1px solid #374151'
                }}>
                    <div>
                        <h1 style={{ fontSize: '28px', fontWeight: 'bold', margin: '0 0 8px 0' }}>
                            Welcome back, {user?.name}!
                        </h1>
                        <p style={{ color: '#9ca3af', margin: 0 }}>
                            Manage your shortened URLs and track their performance
                        </p>
                    </div>
                    <button
                        onClick={logout}
                        style={{
                            backgroundColor: '#ef4444',
                            color: '#ffffff',
                            padding: '10px 20px',
                            borderRadius: '8px',
                            border: 'none',
                            fontSize: '14px',
                            fontWeight: '600',
                            cursor: 'pointer'
                        }}
                    >
                        Sign Out
                    </button>
                </div>

                {/* Stats Cards */}
                <div style={{
                    display: 'grid',
                    gridTemplateColumns: 'repeat(auto-fit, minmax(200px, 1fr))',
                    gap: '20px',
                    marginBottom: '32px'
                }}>
                    <div style={{
                        backgroundColor: '#1f2937',
                        padding: '20px',
                        borderRadius: '12px',
                        border: '1px solid #374151'
                    }}>
                        <h3 style={{ color: '#eab308', fontSize: '14px', fontWeight: '600', margin: '0 0 8px 0' }}>
                            Total URLs
                        </h3>
                        <p style={{ fontSize: '24px', fontWeight: 'bold', margin: 0 }}>
                            {urls.length}
                        </p>
                    </div>
                    <div style={{
                        backgroundColor: '#1f2937',
                        padding: '20px',
                        borderRadius: '12px',
                        border: '1px solid #374151'
                    }}>
                        <h3 style={{ color: '#eab308', fontSize: '14px', fontWeight: '600', margin: '0 0 8px 0' }}>
                            Total Clicks
                        </h3>
                        <p style={{ fontSize: '24px', fontWeight: 'bold', margin: 0 }}>
                            {urls.reduce((total, url) => total + url.clickCount, 0)}
                        </p>
                    </div>
                    <div style={{
                        backgroundColor: '#1f2937',
                        padding: '20px',
                        borderRadius: '12px',
                        border: '1px solid #374151'
                    }}>
                        <h3 style={{ color: '#eab308', fontSize: '14px', fontWeight: '600', margin: '0 0 8px 0' }}>
                            Active URLs
                        </h3>
                        <p style={{ fontSize: '24px', fontWeight: 'bold', margin: 0 }}>
                            {urls.filter(url => url.isActive).length}
                        </p>
                    </div>
                </div>

                {/* URLs List */}
                <div style={{
                    backgroundColor: '#1f2937',
                    borderRadius: '12px',
                    border: '1px solid #374151',
                    overflow: 'hidden'
                }}>
                    <div style={{ padding: '20px', borderBottom: '1px solid #374151' }}>
                        <h2 style={{ fontSize: '20px', fontWeight: 'bold', margin: 0 }}>
                            Your URLs
                        </h2>
                    </div>

                    {loading ? (
                        <div style={{ padding: '40px', textAlign: 'center' }}>
                            <div style={{
                                width: '40px',
                                height: '40px',
                                border: '3px solid #374151',
                                borderTop: '3px solid #eab308',
                                borderRadius: '50%',
                                margin: '0 auto 16px',
                                animation: 'spin 1s linear infinite'
                            }}></div>
                            <p style={{ color: '#9ca3af', margin: 0 }}>Loading your URLs...</p>
                        </div>
                    ) : error ? (
                        <div style={{ padding: '40px', textAlign: 'center' }}>
                            <p style={{ color: '#ef4444', margin: 0 }}>{error}</p>
                        </div>
                    ) : urls.length === 0 ? (
                        <div style={{ padding: '40px', textAlign: 'center' }}>
                            <p style={{ color: '#9ca3af', margin: 0 }}>
                                You haven't created any URLs yet. Go to the home page to create your first one!
                            </p>
                        </div>
                    ) : (
                        <div style={{ padding: '0' }}>
                            {urls.map((url, index) => (
                                <div
                                    key={url.id}
                                    style={{
                                        padding: '20px',
                                        borderBottom: index < urls.length - 1 ? '1px solid #374151' : 'none'
                                    }}
                                >
                                    {editingUrl === url.id ? (
                                        // Edit Mode
                                        <div style={{ display: 'flex', flexDirection: 'column', gap: '16px' }}>
                                            <div>
                                                <label style={{ display: 'block', color: '#d1d5db', marginBottom: '8px', fontSize: '14px' }}>
                                                    Title
                                                </label>
                                                <input
                                                    type="text"
                                                    value={editForm.title}
                                                    onChange={(e) => setEditForm({ ...editForm, title: e.target.value })}
                                                    placeholder="Enter a title for this URL"
                                                    style={{
                                                        width: '100%',
                                                        padding: '8px 12px',
                                                        backgroundColor: '#374151',
                                                        border: '1px solid #4b5563',
                                                        borderRadius: '6px',
                                                        color: '#ffffff',
                                                        fontSize: '14px',
                                                        outline: 'none',
                                                        boxSizing: 'border-box'
                                                    }}
                                                />
                                            </div>
                                            <div>
                                                <label style={{ display: 'block', color: '#d1d5db', marginBottom: '8px', fontSize: '14px' }}>
                                                    Expiration Date
                                                </label>
                                                <input
                                                    type="date"
                                                    value={editForm.expiresAt}
                                                    onChange={(e) => setEditForm({ ...editForm, expiresAt: e.target.value })}
                                                    style={{
                                                        padding: '8px 12px',
                                                        backgroundColor: '#374151',
                                                        border: '1px solid #4b5563',
                                                        borderRadius: '6px',
                                                        color: '#ffffff',
                                                        fontSize: '14px',
                                                        outline: 'none'
                                                    }}
                                                />
                                            </div>
                                            <div style={{ display: 'flex', gap: '12px' }}>
                                                <button
                                                    onClick={() => handleUpdateUrl(url.id)}
                                                    style={{
                                                        backgroundColor: '#10b981',
                                                        color: '#ffffff',
                                                        padding: '8px 16px',
                                                        borderRadius: '6px',
                                                        border: 'none',
                                                        fontSize: '14px',
                                                        fontWeight: '600',
                                                        cursor: 'pointer'
                                                    }}
                                                >
                                                    Save
                                                </button>
                                                <button
                                                    onClick={() => setEditingUrl(null)}
                                                    style={{
                                                        backgroundColor: '#6b7280',
                                                        color: '#ffffff',
                                                        padding: '8px 16px',
                                                        borderRadius: '6px',
                                                        border: 'none',
                                                        fontSize: '14px',
                                                        fontWeight: '600',
                                                        cursor: 'pointer'
                                                    }}
                                                >
                                                    Cancel
                                                </button>
                                            </div>
                                        </div>
                                    ) : (
                                        // View Mode
                                        <div>
                                            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', marginBottom: '12px' }}>
                                                <div style={{ flex: 1 }}>
                                                    <h3 style={{ 
                                                        fontSize: '16px', 
                                                        fontWeight: '600', 
                                                        margin: '0 0 4px 0',
                                                        color: url.title ? '#ffffff' : '#9ca3af'
                                                    }}>
                                                        {url.title || 'Untitled URL'}
                                                    </h3>
                                                    <div style={{ display: 'flex', alignItems: 'center', gap: '8px', marginBottom: '8px' }}>
                                                        <a
                                                            href={url.shortUrl}
                                                            target="_blank"
                                                            rel="noopener noreferrer"
                                                            style={{
                                                                color: '#eab308',
                                                                textDecoration: 'none',
                                                                fontFamily: 'monospace',
                                                                fontSize: '14px',
                                                                fontWeight: '600'
                                                            }}
                                                        >
                                                            {url.shortUrl}
                                                        </a>
                                                        <button
                                                            onClick={() => copyToClipboard(url.shortUrl)}
                                                            style={{
                                                                backgroundColor: 'transparent',
                                                                border: 'none',
                                                                color: '#9ca3af',
                                                                cursor: 'pointer',
                                                                fontSize: '12px'
                                                            }}
                                                            title="Copy to clipboard"
                                                        >
                                                            📋
                                                        </button>
                                                    </div>
                                                    <p style={{ 
                                                        color: '#9ca3af', 
                                                        fontSize: '14px', 
                                                        margin: 0,
                                                        wordBreak: 'break-all'
                                                    }}>
                                                        {url.originalUrl}
                                                    </p>
                                                </div>
                                                <div style={{ display: 'flex', gap: '8px', marginLeft: '16px' }}>
                                                    <button
                                                        onClick={() => handleEditUrl(url)}
                                                        style={{
                                                            backgroundColor: '#3b82f6',
                                                            color: '#ffffff',
                                                            padding: '6px 12px',
                                                            borderRadius: '6px',
                                                            border: 'none',
                                                            fontSize: '12px',
                                                            fontWeight: '600',
                                                            cursor: 'pointer'
                                                        }}
                                                    >
                                                        Edit
                                                    </button>
                                                    <button
                                                        onClick={() => handleDeleteUrl(url.id)}
                                                        style={{
                                                            backgroundColor: '#ef4444',
                                                            color: '#ffffff',
                                                            padding: '6px 12px',
                                                            borderRadius: '6px',
                                                            border: 'none',
                                                            fontSize: '12px',
                                                            fontWeight: '600',
                                                            cursor: 'pointer'
                                                        }}
                                                    >
                                                        Delete
                                                    </button>
                                                </div>
                                            </div>
                                            
                                            <div style={{
                                                display: 'grid',
                                                gridTemplateColumns: 'repeat(auto-fit, minmax(120px, 1fr))',
                                                gap: '16px',
                                                fontSize: '12px',
                                                color: '#9ca3af'
                                            }}>
                                                <div>
                                                    <span style={{ fontWeight: '600' }}>Clicks:</span> {url.clickCount}
                                                </div>
                                                <div>
                                                    <span style={{ fontWeight: '600' }}>Created:</span> {formatDate(url.createdAt)}
                                                </div>
                                                {url.expiresAt && (
                                                    <div>
                                                        <span style={{ fontWeight: '600' }}>Expires:</span> {formatDate(url.expiresAt)}
                                                    </div>
                                                )}
                                                {url.lastAccessedAt && (
                                                    <div>
                                                        <span style={{ fontWeight: '600' }}>Last accessed:</span> {formatDate(url.lastAccessedAt)}
                                                    </div>
                                                )}
                                            </div>
                                        </div>
                                    )}
                                </div>
                            ))}
                        </div>
                    )}
                </div>
            </div>

            <style>{`
                @keyframes spin {
                    0% { transform: rotate(0deg); }
                    100% { transform: rotate(360deg); }
                }
            `}</style>
        </div>
    );
};