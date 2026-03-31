import { BrowserRouter, Routes, Route } from "react-router-dom";

import Login from "./pages/Login";
import Register from "./pages/Register";
import Home from "./pages/Home";

import ProtectedRoute from "./components/ProtectedRoute";

import RideDetails from "./pages/RideDetails";
import MyRideRequests from "./pages/MyRideRequests";
import DriverRequests from "./pages/DriverRequests";
import CreateRide from "./pages/CreateRide";
import DriverRides from "./pages/DriverRides.jsx";

import UserProfile from "./pages/UserProfile.jsx";
import RatePastRides from "./pages/RatePastRides.jsx";
import PastRideDetails from "./pages/PastRideDetails";

import UserReviews from "./pages/UserReviews";
import UpcomingRides from "./pages/UpcomingRides";
import RideChat from "./pages/RideChat";

import PastRides from "./pages/PastRides";

function App() {
  return (
    <BrowserRouter>

      <Routes>

        {/* AUTH */}
        <Route path="/login" element={<Login />} />
        <Route path="/register" element={<Register />} />

        {/* HOME */}
        <Route
          path="/"
          element={
            <ProtectedRoute>
              <Home />
            </ProtectedRoute>
          }
        />

        <Route
          path="/past-rides"
          element={
            <ProtectedRoute>
              <PastRides />
            </ProtectedRoute>
          }
        />

        {/* UPCOMING RIDES */}
        <Route
          path="/upcoming-rides"
          element={
            <ProtectedRoute>
              <UpcomingRides />
            </ProtectedRoute>
          }
        />

        {/* RIDE CHAT */}
        <Route
          path="/rides/:rideId/chat"
          element={
            <ProtectedRoute>
              <RideChat />
            </ProtectedRoute>
          }
        />

        {/* USER REVIEWS */}
        <Route
          path="/users/:userId/reviews"
          element={
            <ProtectedRoute>
              <UserReviews />
            </ProtectedRoute>
          }
        />

        {/* DRIVER RIDES */}
        <Route
          path="/my-rides"
          element={
            <ProtectedRoute>
              <DriverRides />
            </ProtectedRoute>
          }
        />

        {/* CREATE RIDE */}
        <Route
          path="/create-ride"
          element={
            <ProtectedRoute>
              <CreateRide />
            </ProtectedRoute>
          }
        />

        {/* DRIVER REQUESTS */}
        <Route
          path="/driver-requests"
          element={
            <ProtectedRoute>
              <DriverRequests />
            </ProtectedRoute>
          }
        />

        <Route
          path="/ride-requests/:rideId"
          element={
            <ProtectedRoute>
              <DriverRequests />
            </ProtectedRoute>
          }
        />

        {/* MY REQUESTS */}
        <Route
          path="/my-requests"
          element={
            <ProtectedRoute>
              <MyRideRequests />
            </ProtectedRoute>
          }
        />

        {/* PROFILE */}
        <Route
          path="/profile"
          element={
            <ProtectedRoute>
              <UserProfile />
            </ProtectedRoute>
          }
        />

        {/* RATE PAST RIDES */}
        <Route
          path="/rate-rides"
          element={
            <ProtectedRoute>
              <RatePastRides />
            </ProtectedRoute>
          }
        />

        {/* PAST RIDE DETAILS */}
        <Route
          path="/past-rides/:rideId"
          element={
            <ProtectedRoute>
              <PastRideDetails />
            </ProtectedRoute>
          }
        />

        {/* RIDE DETAILS */}
        <Route
          path="/rides/:id"
          element={
            <ProtectedRoute>
              <RideDetails />
            </ProtectedRoute>
          }
        />

      </Routes>

    </BrowserRouter>
  );
}

export default App;