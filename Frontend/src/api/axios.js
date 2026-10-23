import axios from "axios";

const api = axios.create({
  baseURL: "https://localhost:7261/api"
});

// Attach JWT automatically
api.interceptors.request.use((config) => {
  const token = localStorage.getItem("token");

  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }

  return config;
});

// Handle expired / invalid token
api.interceptors.response.use(
  (response) => response,
  (error) => {
    // A failed login is also a 401; let the login page show the error instead of reloading
    const isLoginRequest = error.config?.url?.toLowerCase().includes("/users/login");

    if (error.response && error.response.status === 401 && !isLoginRequest) {
      localStorage.removeItem("token");
      window.location.href = "/login";
    }

    return Promise.reject(error);
  }
);

export default api;