import { screen, waitFor } from "@testing-library/react";
import { http, HttpResponse } from "msw/http";
import { beforeEach, describe, expect, it } from "vitest";
import i18n from ".";
import { API, apiError, server } from "../test/server";
import { logIn, renderPage } from "../test/utils";
import Home from "../pages/Home";
import Login from "../pages/Login";
import ResetPassword from "../pages/ResetPassword";

describe("the language switch", () => {
  it("changes the login page with one click, and back", async () => {
    const { user } = renderPage(<Login />, { route: "/login", path: "/login" });
    expect(screen.getByText("Made by Vasil Tasev (work in progress)")).toBeInTheDocument();

    await user.click(screen.getByRole("button", { name: "Префрли на македонски" }));

    expect(screen.getByRole("button", { name: "Најави се" })).toBeInTheDocument();
    expect(screen.getByLabelText("Е-пошта")).toBeInTheDocument();
    expect(screen.getByText("Направено од Васил Тасев (проектот е во развој)")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Услови за користење" })).toBeInTheDocument();

    await user.click(screen.getByRole("button", { name: "Switch to English" }));
    expect(screen.getByRole("button", { name: "Log in" })).toBeInTheDocument();
  });
});

describe("the app in Macedonian", () => {
  beforeEach(() => i18n.changeLanguage("mk"));

  it("asks the backend for Macedonian messages and shows them", async () => {
    let language;
    server.use(http.post(`${API}/users/login`, ({ request }) => {
      language = request.headers.get("Accept-Language");
      return apiError(403, "Оваа сметка е суспендирана.");
    }));
    const { user } = renderPage(<Login />, { route: "/login", path: "/login" });

    await user.type(screen.getByLabelText("Е-пошта"), "ana@example.com");
    await user.type(screen.getByLabelText("Лозинка"), "Secret123");
    await user.click(screen.getByRole("button", { name: "Најави се" }));

    expect(await screen.findByRole("alert")).toHaveTextContent("Оваа сметка е суспендирана.");
    expect(language).toBe("mk");
  });

  it("shows the cities in Cyrillic and searches with the chosen ones", async () => {
    logIn();
    let query, search;
    server.use(
      http.get(`${API}/cities/search`, ({ request }) => {
        query = new URL(request.url).searchParams.get("query");
        return HttpResponse.json([{ id: 3, name: "Ohrid" }]);
      }),
      http.get(`${API}/rides/search`, ({ request }) => {
        search = new URL(request.url).searchParams;
        return HttpResponse.json([]);
      }));
    const { user } = renderPage(<Home />, { route: "/?from=1&fromName=Skopje&to=2&toName=Bitola" });

    expect(await screen.findByDisplayValue("Скопје")).toBeInTheDocument();
    const to = screen.getByDisplayValue("Битола");
    await user.clear(to);
    await user.type(to, "ох");
    await user.click(await screen.findByText("Охрид"));
    await user.click(screen.getByRole("button", { name: "Пребарај" }));

    expect(screen.getByLabelText("Подреди по")).toHaveDisplayValue("Најрано поаѓање");
    expect(query).toBe("ох");
    expect(to).toHaveValue("Охрид");
    await waitFor(() => expect(search.get("ToCityId")).toBe("3"));
  });

  it("still recognises an expired password link", async () => {
    server.use(http.post(`${API}/users/reset-password`, () =>
      apiError(400, "Врската е неважечка или истечена. Побарајте нова.")));
    const { user } = renderPage(<ResetPassword />, { route: "/reset-password?token=old", path: "/reset-password" });

    await user.type(screen.getByLabelText("Нова лозинка"), "Secret123");
    await user.type(screen.getByLabelText("Повторете ја новата лозинка"), "Secret123");
    await user.click(screen.getByRole("button", { name: "Зачувај нова лозинка" }));

    expect(await screen.findByRole("button", { name: "Испрати ми нова врска" })).toBeInTheDocument();
  });
});
