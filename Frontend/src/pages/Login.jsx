import { useState } from "react";
import { useNavigate } from "react-router-dom";
import api from "../api/axios";

function Login() {
  const navigate = useNavigate();

  const [form, setForm] = useState({
    email: "",
    password: ""
  });

  const [error, setError] = useState("");

  const handleChange = (e) => {
    setForm({
      ...form,
      [e.target.name]: e.target.value
    });
  };

  const handleLogin = async (e) => {
    e.preventDefault();
    setError("");

    try {
      const response = await api.post("/users/login", form);
      const token = response.data.token;

      localStorage.setItem("token", token);

      navigate("/");
    } catch (err) {
      if (err.response?.status === 401) {
        setError("Invalid credentials");
      } else {
        setError("Login failed");
      }
    }
  };

  return (
    <div style={pageContainer}>
      <div style={loginCard}>

        <h1>Ride Fixer</h1>
        <h2 style={title}>Login</h2>

        <form onSubmit={handleLogin} style={{ width: "100%" }}>

          <input
            type="email"
            name="email"
            placeholder="Email"
            value={form.email}
            onChange={handleChange}
            required
            style={input}
          />

          <input
            type="password"
            name="password"
            placeholder="Password"
            value={form.password}
            onChange={handleChange}
            required
            style={{ ...input, marginTop: "12px" }}
          />

          <button type="submit" style={loginButton}>
            Login
          </button>

        </form>

        {error && <p style={errorText}>{error}</p>}

        <button
          onClick={() => navigate("/register")}
          style={registerButton}
        >
          Don't have an account? Register
        </button>

      </div>
    </div>
  );
}

export default Login;


/* PAGE */

const pageContainer = {
  position: "fixed",
  top: 0,
  left: 0,
  width: "100vw",
  height: "100vh",
  display: "flex",
  justifyContent: "center",
  alignItems: "center",
  background: "#F3F4F6"
};


/* CARD */

const loginCard = {
  width: "380px",
  background: "white",
  padding: "35px",
  borderRadius: "12px",
  boxShadow: "0 4px 15px rgba(0,0,0,0.08)",
  display: "flex",
  flexDirection: "column",
  alignItems: "center"
};


/* TITLE */

const title = {
  color: "#1E3A8A",
  marginBottom: "20px"
};


/* INPUT */

const input = {
  width: "100%",
  padding: "11px",
  borderRadius: "6px",
  border: "1px solid #ccc",
  fontSize: "14px"
};


/* BUTTONS */

const loginButton = {
  marginTop: "16px",
  width: "100%",
  padding: "11px",
  background: "#1E3A8A",
  color: "white",
  border: "none",
  borderRadius: "6px",
  cursor: "pointer",
  fontWeight: "600"
};

const registerButton = {
  marginTop: "15px",
  width: "100%",
  padding: "10px",
  borderRadius: "6px",
  border: "1px solid #1E3A8A",
  background: "white",
  color: "#1E3A8A",
  cursor: "pointer"
};


/* ERROR */

const errorText = {
  color: "#ff4d4f",
  marginTop: "12px"
};