import { useState } from "react";
import { useNavigate } from "react-router-dom";
import api from "../api/axios";

function Register() {
  const navigate = useNavigate();

  const [form, setForm] = useState({
    name: "",
    lastName: "",
    email: "",
    password: "",
    phone: "",
    gender: "",
    dateOfBirth: ""
  });

  const [error, setError] = useState("");

  const handleChange = (e) => {
    setForm({
      ...form,
      [e.target.name]: e.target.value
    });
  };

  const handleRegister = async (e) => {
    e.preventDefault();
    setError("");

    try {
      await api.post("/users/register", {
        ...form,
        gender: parseInt(form.gender)
      });

      navigate("/login");
    } catch (err) {
      if (err.response?.status === 400) {
        setError(err.response.data.message || "Invalid data");
      } else {
        setError("Registration failed");
      }
    }
  };

  return (
    <div style={pageContainer}>
      <div style={registerCard}>

        <h2 style={title}>Register</h2>

        <form onSubmit={handleRegister} style={{ width: "100%" }}>

          <input
            type="text"
            name="name"
            placeholder="First Name"
            value={form.name}
            onChange={handleChange}
            required
            style={input}
          />

          <input
            type="text"
            name="lastName"
            placeholder="Last Name"
            value={form.lastName}
            onChange={handleChange}
            required
            style={{ ...input, marginTop: "12px" }}
          />

          <input
            type="email"
            name="email"
            placeholder="Email"
            value={form.email}
            onChange={handleChange}
            required
            style={{ ...input, marginTop: "12px" }}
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

          <input
            type="text"
            name="phone"
            placeholder="Phone"
            value={form.phone}
            onChange={handleChange}
            required
            style={{ ...input, marginTop: "12px" }}
          />

          <select
            name="gender"
            value={form.gender}
            onChange={handleChange}
            required
            style={{ ...input, marginTop: "12px" }}
          >
            <option value="">Select gender</option>
            <option value="0">Male</option>
            <option value="1">Female</option>
          </select>

          <input
            type="date"
            name="dateOfBirth"
            value={form.dateOfBirth}
            onChange={handleChange}
            required
            style={{ ...input, marginTop: "12px" }}
          />

          <button type="submit" style={registerButton}>
            Register
          </button>

        </form>

        {error && <p style={errorText}>{error}</p>}

        <button
          onClick={() => navigate("/login")}
          style={loginButton}
        >
          Already have an account? Login
        </button>

      </div>
    </div>
  );
}

export default Register;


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

const registerCard = {
  width: "400px",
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

const registerButton = {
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

const loginButton = {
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