import { BrowserRouter, Routes, Route, Navigate } from "react-router-dom";

import Login from "./pages/Login";
import Register from "./pages/Register";
import InfoPage from "./pages/InfoPage";
import ForgotPassword from "./pages/ForgotPassword";
import ResetPassword from "./pages/ResetPassword";
import ConfirmEmail from "./pages/ConfirmEmail";
import Home from "./pages/Home";

import ProtectedRoute from "./components/ProtectedRoute";

import MyRideRequests from "./pages/MyRideRequests";
import CreateRide from "./pages/CreateRide";
import DriverRides from "./pages/DriverRides.jsx";

import UserProfile from "./pages/UserProfile.jsx";
import RatePastRides from "./pages/RatePastRides.jsx";

import UserReviews from "./pages/UserReviews";
import UpcomingRides from "./pages/UpcomingRides";

import PastRides from "./pages/PastRides";
import RideAlerts from "./pages/RideAlerts";
import WaitingLists from "./pages/WaitingLists";

import AdminRoute from "./components/admin/AdminRoute";
import AdminDashboard from "./pages/admin/AdminDashboard";
import AdminUsers from "./pages/admin/AdminUsers";
import AdminUserDetail from "./pages/admin/AdminUserDetail";
import AdminRides from "./pages/admin/AdminRides";
import AdminRideDetail from "./pages/admin/AdminRideDetail";
import AdminReviews from "./pages/admin/AdminReviews";
import AdminAuditLog from "./pages/admin/AdminAuditLog";
import AdminReports from "./pages/admin/AdminReports";
import AdminAdmins from "./pages/admin/AdminAdmins";

function App() {
  return (
    <BrowserRouter>

      <Routes>

        {/* AUTH */}
        <Route path="/login" element={<Login />} />
        <Route path="/register" element={<Register />} />
        <Route path="/forgot-password" element={<ForgotPassword />} />
        <Route path="/reset-password" element={<ResetPassword />} />
        <Route path="/confirm-email" element={<ConfirmEmail />} />

        {/* PUBLIC INFO PAGES */}
        <Route path="/terms" element={<InfoPage pageKey="terms" />} />
        <Route path="/privacy" element={<InfoPage pageKey="privacy" />} />
        <Route path="/help-safety" element={<InfoPage pageKey="helpSafety" />} />
        <Route path="/community-guidelines" element={<InfoPage pageKey="communityGuidelines" />} />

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

        <Route
          path="/ride-alerts"
          element={
            <ProtectedRoute>
              <RideAlerts />
            </ProtectedRoute>
          }
        />

        <Route
          path="/waiting-lists"
          element={
            <ProtectedRoute>
              <WaitingLists />
            </ProtectedRoute>
          }
        />

        {/* ADMIN AREA (admin account only) */}
        <Route path="/admin" element={<AdminRoute><AdminDashboard /></AdminRoute>} />
        <Route path="/admin/users" element={<AdminRoute><AdminUsers /></AdminRoute>} />
        <Route path="/admin/users/:userId" element={<AdminRoute><AdminUserDetail /></AdminRoute>} />
        <Route path="/admin/rides" element={<AdminRoute><AdminRides /></AdminRoute>} />
        <Route path="/admin/rides/:rideId" element={<AdminRoute><AdminRideDetail /></AdminRoute>} />
        <Route path="/admin/reviews" element={<AdminRoute><AdminReviews /></AdminRoute>} />
        <Route path="/admin/reports" element={<AdminRoute><AdminReports /></AdminRoute>} />
        <Route path="/admin/audit-log" element={<AdminRoute><AdminAuditLog /></AdminRoute>} />
        <Route path="/admin/admins" element={<AdminRoute><AdminAdmins /></AdminRoute>} />

        {/* UNKNOWN URLS */}
        <Route path="*" element={<Navigate to="/" replace />} />

      </Routes>

    </BrowserRouter>
  );
}

export default App;