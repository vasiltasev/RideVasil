import { screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { logIn, renderPage } from "../test/utils";
import ProtectedRoute from "./ProtectedRoute";

// Wraps every page except login/register: decides who may see it.
describe("ProtectedRoute", () => {
  const page = <ProtectedRoute><h1>My rides</h1></ProtectedRoute>;

  it("sends visitors without a login to the login page", () => {
    renderPage(page, { route: "/my-rides", path: "/my-rides" });

    expect(screen.queryByRole("heading", { name: "My rides" })).not.toBeInTheDocument();
    expect(screen.getByTestId("location")).toHaveTextContent("/login");
  });

  it("shows the page to a logged-in rider", () => {
    logIn("User");

    renderPage(page, { route: "/my-rides", path: "/my-rides" });

    expect(screen.getByRole("heading", { name: "My rides" })).toBeInTheDocument();
    expect(screen.getByTestId("location")).toHaveTextContent("/my-rides");
  });

  it("sends the admin account to the admin area", () => {
    logIn("Admin");

    renderPage(page, { route: "/my-rides", path: "/my-rides" });

    expect(screen.getByTestId("location")).toHaveTextContent("/admin");
  });
});
