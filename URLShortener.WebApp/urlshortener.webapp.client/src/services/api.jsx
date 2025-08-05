import axios from 'axios';

// Configure axios to use your API Gateway
const API_BASE_URL = 'https://localhost:5280'; // Your API Gateway URL

const api = axios.create({
    baseURL: API_BASE_URL,
    headers: {
        'Content-Type': 'application/json',
    },
});

// Request interceptor
api.interceptors.request.use(
    (config) => {
        console.log('Making request to:', config.url);
        return config;
    },
    (error) => {
        return Promise.reject(error);
    }
);

// Response interceptor
api.interceptors.response.use(
    (response) => {
        return response;
    },
    (error) => {
        console.error('API Error:', error.response?.data || error.message);
        return Promise.reject(error);
    }
);

// API Functions
export const apiService = {
    // Health checks
    getHealth: () => api.get('/api/health'),
    getServicesHealth: () => api.get('/api/health/services'),

    // Redis test endpoints
    testRedisConnection: () => api.get('/api/redistest/connection'),
    testCacheService: () => api.get('/api/redistest/cache-service'),
    testRedisPerformance: () => api.get('/api/redistest/performance'),

    // User endpoints (via gateway)
    registerUser: (userData) => api.post('/api/users/register', userData),
    loginUser: (credentials) => api.post('/api/users/login', credentials),
    getUser: (userId) => api.get(`/api/users/${userId}`),
    updateUser: (userId, userData) => api.put(`/api/users/${userId}`, userData),
    deleteUser: (userId) => api.delete(`/api/users/${userId}`),
    checkEmailAvailability: (email) => api.get(`/api/users/check-email?email=${encodeURIComponent(email)}`),
    getUserByEmail: (email) => api.get(`/api/users/by-email?email=${encodeURIComponent(email)}`),

    // URL endpoints (via gateway)
    createShortUrl: (request) => api.post('/api/urls', request),
    getUrlInfo: (shortCode) => api.get(`/api/urls/${shortCode}/info`),
    getUserUrls: (userId) => api.get(`/api/urls/user/${userId}`),
    updateUrl: (urlId, updateData) => api.put(`/api/urls/${urlId}`, updateData),
    deleteUrl: (urlId, userId = null) => api.delete(`/api/urls/${urlId}${userId ? `?userId=${userId}` : ''}`),
    checkShortCodeAvailability: (shortCode) => api.get(`/api/urls/check/${shortCode}`),

    // Redirect endpoint
    redirect: (shortCode) => api.get(`/${shortCode}`),
};

export default api;