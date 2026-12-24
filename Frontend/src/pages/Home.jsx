import { useEffect, useState } from "react";
import { useLocation, useNavigate, useSearchParams } from "react-router-dom";
import { ArrowLeftRight, ArrowRight, ArrowUpRight, CircleDot, Hourglass, MapPin, Search, ShieldCheck, SlidersHorizontal, Star } from "lucide-react";
import MadeBy from "../components/MadeBy";
import Navbar from "../components/Navbar";
import api from "../api/axios";
import Avatar from "../components/ui/Avatar";
import Button from "../components/ui/Button";
import Card from "../components/ui/Card";
import StatusBadge from "../components/ui/StatusBadge";
import TextField from "../components/ui/TextField";
import RideAlertPrompt from "../components/RideAlertPrompt";
import DemoRoutes from "../components/DemoRoutes";
import { API_HOST } from "../config";
import { useTranslation } from "react-i18next";
import i18n from "../i18n";
import { cityLabel } from "../utils/cities";
import { formatDate, formatTime } from "../utils/dates";


// "sortBy:sortOrder" values; "" = backend default (earliest departure first)
const SORT_OPTIONS = [
  { value: "", labelKey: "home.sort.earliest" },
  { value: "departure:desc", labelKey: "home.sort.latest" },
  { value: "price:asc", labelKey: "home.sort.cheapest" },
  { value: "price:desc", labelKey: "home.sort.dearest" }
];

function Home({ demoRoutes }) {
  const { t } = useTranslation();

  const navigate = useNavigate();

  // a link like /?from=1&fromName=Skopje&to=2&toName=Ohrid&date=2026-11-14 (from a ride alert) fills in the search
  const [searchParams] = useSearchParams();
  const linkedSearch = searchParams.get("from") && searchParams.get("to");

  const [fromCity, setFromCity] = useState(() => (linkedSearch ? searchParams.get("fromName") || "" : ""));
  const [toCity, setToCity] = useState(() => (linkedSearch ? searchParams.get("toName") || "" : ""));

  const [fromCityId, setFromCityId] = useState(() => (linkedSearch ? Number(searchParams.get("from")) || null : null));
  const [toCityId, setToCityId] = useState(() => (linkedSearch ? Number(searchParams.get("to")) || null : null));

  const [fromSuggestions, setFromSuggestions] = useState([]);

  // phones: the filter panel is folded away behind a button so results come first
  const [filtersOpen, setFiltersOpen] = useState(false);
  const [toSuggestions, setToSuggestions] = useState([]);

  const [departureDate, setDepartureDate] = useState(() => (linkedSearch ? searchParams.get("date") || "" : ""));

  const [driverGender, setDriverGender] = useState("");
  const [sort, setSort] = useState("");
  const [minSeats, setMinSeats] = useState("");
  const [minRating, setMinRating] = useState("");
  const [maxPrice, setMaxPrice] = useState("");
  const [hideFull, setHideFull] = useState(false);

  const [rides, setRides] = useState([]);
  const [loading, setLoading] = useState(false);
  const [hasSearched, setHasSearched] = useState(false);

  const [searchError, setSearchError] = useState("");
  const [rideErrors, setRideErrors] = useState({});

  const [page, setPage] = useState(1);

  // the route of the last successful search (for "Notify me about new rides")
  const [lastSearch, setLastSearch] = useState(null);

  // opened from a link with a route: search right away (once; the page remounts for a new link)
  useEffect(() => {
    if (linkedSearch && fromCityId && toCityId) performSearch(1);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const searchCities = async (query, setSuggestions) => {

    if (!query) {
      setSuggestions([]);
      return;
    }

    try {

      const res = await api.get("/cities/search", {
        params: { query }
      });

      setSuggestions(res.data);

    } catch (err) {
      console.error("City search error:", err);
    }
  };

  const handleFromChange = (e) => {

    const value = e.target.value;

    setFromCity(value);
    setFromCityId(null);

    searchCities(value, setFromSuggestions);
  };

  const handleToChange = (e) => {

    const value = e.target.value;

    setToCity(value);
    setToCityId(null);

    searchCities(value, setToSuggestions);
  };

  const selectFromCity = (city) => {

    setFromCity(city.name);
    setFromCityId(city.id);
    setFromSuggestions([]);
  };

  const selectToCity = (city) => {

    setToCity(city.name);
    setToCityId(city.id);
    setToSuggestions([]);
  };

  const swapCities = () => {

    setFromCity(toCity);
    setFromCityId(toCityId);
    setToCity(fromCity);
    setToCityId(fromCityId);
    setFromSuggestions([]);
    setToSuggestions([]);
  };

  // overrides lets "Reset all filters" search with cleared values before the state updates
  const performSearch = async (targetPage, overrides = {}) => {

    const f = { sort, driverGender, minSeats, minRating, maxPrice, hideFull, ...overrides };

    setSearchError("");

    if (!fromCityId || !toCityId) {
      setSearchError(i18n.t("common.pleaseSelectBothCitiesFrom"));
      return;
    }

    setLoading(true);

    try {

      const params = {
        FromCityId: fromCityId,
        ToCityId: toCityId,
        DepartureDate: departureDate || null,
        Page: targetPage,
        PageSize: 10
      };

      if (f.driverGender !== "")
        params.DriverGender = parseInt(f.driverGender);

      if (f.sort) {
        const [sortBy, sortOrder] = f.sort.split(":");
        params.SortBy = sortBy;
        params.SortOrder = sortOrder;
      }

      if (f.minSeats !== "")
        params.MinSeats = parseInt(f.minSeats);
      else if (f.hideFull)
        params.MinSeats = 1; // only rides with at least one free seat

      if (f.minRating !== "")
        params.MinDriverRating = parseFloat(f.minRating);

      if (f.maxPrice !== "" && Number(f.maxPrice) > 0)
        params.MaxPrice = Number(f.maxPrice);

      const res = await api.get("/rides/search", { params });

      setRides(res.data || []);
      setPage(targetPage);
      setHasSearched(true);
      setLastSearch({ fromCityId, toCityId, fromName: fromCity, toName: toCity, date: departureDate });
      setRideErrors({});

    } catch (err) {

      console.error("SEARCH ERROR:", err);
      setSearchError(err.response?.data?.message || i18n.t("home.failedToSearchRidesPlease"));

    } finally {

      setLoading(false);

    }
  };

  const handleSearch = () => {
    performSearch(1);
  };

  const resetFilters = () => {

    const cleared = { sort: "", driverGender: "", minSeats: "", minRating: "", maxPrice: "", hideFull: false };

    setSort("");
    setDriverGender("");
    setMinSeats("");
    setMinRating("");
    setMaxPrice("");
    setHideFull(false);

    if (hasSearched) performSearch(1, cleared);
  };

  const changePage = (newPage) => {

    if (newPage < 1) return;

    performSearch(newPage);
  };

  const setRideError = (rideId, message) => {
    setRideErrors(prev => ({ ...prev, [rideId]: message }));
  };

  const handleRequestSeat = async (rideId) => {

    try {

      await api.post("/RideRequests/request", { rideId });

      performSearch(page);

    } catch (err) {

      setRideError(rideId, err.response?.data?.message || i18n.t("home.failedToRequestSeat"));

    }
  };

  const handleLeaveRide = async (rideId) => {

    try {

      await api.post(`/RideRequests/${rideId}/leave`);

      performSearch(page);

    } catch {

      setRideError(rideId, i18n.t("common.failedToLeaveRide"));

    }
  };

  const handleJoinWaitlist = async (rideId) => {
    try {
      await api.post(`/rides/${rideId}/waitlist`);
      performSearch(page);
    } catch (err) {
      setRideError(rideId, err.response?.data?.message || i18n.t("home.couldNotJoinTheWaiting"));
    }
  };

  const handleLeaveWaitlist = async (rideId) => {
    try {
      await api.delete(`/rides/${rideId}/waitlist`);
      performSearch(page);
    } catch {
      setRideError(rideId, i18n.t("home.couldNotLeaveTheWaiting"));
    }
  };

  const getRequestStatus = (status) => {

    switch (status) {

      case 0: return { label: i18n.t("home.requestPending"), tone: "accent" };
      case 1: return { label: i18n.t("home.seatConfirmed"), tone: "success" };
      case 2: return { label: i18n.t("home.requestDeclined"), tone: "danger" };
      case 3: return { label: i18n.t("home.requestCancelled"), tone: "neutral" };
      default: return { label: i18n.t("common.unknown"), tone: "neutral" };

    }
  };

  const sortLabel = t(SORT_OPTIONS.find(o => o.value === sort).labelKey);

  return (

    <div style={background}>
      <MadeBy />
      <Navbar />

      <div className="rf-page" style={page_}>

        {/* PAGE INTRODUCTION */}

        <div>
          <div style={eyebrow}>{t("home.theRoadIsBetterTogetherLabel")}</div>
          <h1 style={pageTitle}>{t("home.whereAreYouHeaded")}</h1>
          <p style={pageSubtitle}>{t("home.findASharedRideAnd")}</p>
        </div>

        {/* SEARCH BAR */}

        <Card style={searchCard}>

          <div className="rf-search-bar" style={searchBar}>

            <div style={cityField}>
              <TextField
                label={t("home.leavingFrom")}
                icon={CircleDot}
                type="text"
                placeholder={t("common.fromCity")}
                value={fromCityId ? cityLabel(fromCity) : fromCity}
                onChange={handleFromChange}
                autoComplete="off"
              />
              {fromSuggestions.length > 0 && (
                <div style={suggestionsBox}>
                  {fromSuggestions.map(city => (
                    <div
                      key={city.id}
                      className="rf-suggestion"
                      onClick={() => selectFromCity(city)}
                      style={suggestionItem}
                    >
                      {cityLabel(city.name)}
                    </div>
                  ))}
                </div>
              )}
            </div>

            <button
              type="button"
              className="rf-swap-button"
              onClick={swapCities}
              aria-label={t("home.swapCities")}
              style={swapButton}
            >
              <ArrowLeftRight size={18} strokeWidth={1.5} />
            </button>

            <div style={cityField}>
              <TextField
                label={t("home.goingTo")}
                icon={MapPin}
                type="text"
                placeholder={t("common.toCity")}
                value={toCityId ? cityLabel(toCity) : toCity}
                onChange={handleToChange}
                autoComplete="off"
              />
              {toSuggestions.length > 0 && (
                <div style={suggestionsBox}>
                  {toSuggestions.map(city => (
                    <div
                      key={city.id}
                      className="rf-suggestion"
                      onClick={() => selectToCity(city)}
                      style={suggestionItem}
                    >
                      {cityLabel(city.name)}
                    </div>
                  ))}
                </div>
              )}
            </div>

            <TextField
              label={t("common.departure")}
              type="date"
              value={departureDate}
              onChange={(e) => setDepartureDate(e.target.value)}
            />

            <Button icon={Search} onClick={handleSearch} disabled={loading} style={{ flexShrink: 0 }}>
              {t("home.searchRides")}
            </Button>

          </div>

          {searchError && <div role="alert" style={errorBox}>{searchError}</div>}

        </Card>

        {demoRoutes.length > 0 && <DemoRoutes routes={demoRoutes} />}

        <div className="rf-search-layout" style={layout}>

          {/* FILTER PANEL (on phones it opens with this button) */}

          <div className="rf-filters-toggle">
            <Button variant="secondary" icon={SlidersHorizontal} fullWidth aria-expanded={filtersOpen} onClick={() => setFiltersOpen(o => !o)}>
              {filtersOpen ? t("home.hideFilters") : t("home.filtersSorting")}
            </Button>
          </div>

          <div className="rf-filters" data-open={filtersOpen} style={sidebar}>

            <Card style={filterCard}>

              <h2 style={cardTitle}>{t("home.refineYourRide")}</h2>

              <TextField as="select" label={t("home.sortBy")} value={sort} onChange={(e) => setSort(e.target.value)}>
                {SORT_OPTIONS.map(o => <option key={o.value} value={o.value}>{t(o.labelKey)}</option>)}
              </TextField>

              <TextField as="select" label={t("common.driver")} value={driverGender} onChange={(e) => setDriverGender(e.target.value)}>
                <option value="">{t("home.anyDriver")}</option>
                <option value="0">{t("home.maleDriver")}</option>
                <option value="1">{t("home.femaleDriver")}</option>
              </TextField>

              <label style={checkRow}>
                <input
                  type="checkbox"
                  checked={hideFull}
                  onChange={(e) => {
                    setHideFull(e.target.checked);
                    // applies right away, like a quick toggle
                    if (hasSearched) performSearch(1, { hideFull: e.target.checked });
                  }}
                  style={checkbox}
                />
                {t("home.hideFullRides")}
              </label>

              <TextField as="select" label={t("home.minimumSeats")} value={minSeats} onChange={(e) => setMinSeats(e.target.value)}>
                <option value="">{t("home.any")}</option>
                <option value="1">{t("home.1OrMore")}</option>
                <option value="2">{t("home.2OrMore")}</option>
                <option value="3">{t("home.3OrMore")}</option>
                <option value="4">{t("home.4OrMore")}</option>
              </TextField>

              <TextField as="select" label={t("home.driverRating")} value={minRating} onChange={(e) => setMinRating(e.target.value)}>
                <option value="">{t("home.anyRating")}</option>
                <option value="3">{t("home.3StarsAndUp")}</option>
                <option value="4">{t("home.4StarsAndUp")}</option>
                <option value="4.5">{t("home.45StarsAndUp")}</option>
              </TextField>

              <div style={divider} />

              <TextField
                label={t("home.maximumPricePerSeat")}
                type="number"
                min="1"
                placeholder={t("home.noLimit")}
                value={maxPrice}
                onChange={(e) => setMaxPrice(e.target.value)}
              />

              <Button variant="secondary" fullWidth onClick={handleSearch} disabled={loading}>
                {t("home.applyFilters")}
              </Button>

              <button type="button" className="rf-link" onClick={resetFilters} style={resetLink}>
                {t("home.resetAllFilters")}
              </button>

            </Card>

            <div style={note}>
              <ShieldCheck size={18} strokeWidth={1.5} color="var(--rf-text-secondary)" style={{ flexShrink: 0 }} />
              <span>{t("home.getToKnowYourDriver")}</span>
            </div>

          </div>

          {/* RESULTS */}

          <div style={results}>

            {loading && <p style={mutedText}>{t("home.searchingRides")}</p>}

            {!loading && !hasSearched && (
              <Card style={emptyState}>
                <div style={emptyIcon}><Search size={24} strokeWidth={1.5} color="var(--rf-coral)" /></div>
                <h2 style={cardTitle}>{t("home.findYourNextRide")}</h2>
                <p style={emptyText}>{t("home.chooseWhereYoureLeavingFrom")}</p>
              </Card>
            )}

            {!loading && hasSearched && rides.length === 0 && (
              <Card style={emptyState}>
                <div style={emptyIcon}><Search size={24} strokeWidth={1.5} color="var(--rf-coral)" /></div>
                <h2 style={cardTitle}>{t("home.noRidesMatchYourSearch")}</h2>
                <p style={emptyText}>{t("home.tryAnotherDateOrA")}</p>
              </Card>
            )}

            {!loading && hasSearched && rides.length === 0 && lastSearch && (
              <RideAlertPrompt key={JSON.stringify(lastSearch)} search={lastSearch} />
            )}

            {!loading && rides.length > 0 && (

              <>
                <div style={resultsHeader}>
                  <span style={resultsCount}>
                    {t("home.available", { count: rides.length })}{page > 1 ? ` · ${t("home.page", { page })}` : ""}
                  </span>
                  <span style={mutedSmall}>{t("home.sortedBy", { order: sortLabel.toLowerCase() })}</span>
                </div>

                {lastSearch && <RideAlertPrompt key={JSON.stringify(lastSearch)} search={lastSearch} />}

                {rides.map(ride => {

                  const request = ride.myRequestStatus != null ? getRequestStatus(ride.myRequestStatus) : null;
                  const departure = new Date(ride.departureTime);

                  return (

                    <Card key={ride.id} style={rideCard}>

                      <div style={rideTop}>
                        <div
                          onClick={() => navigate(`/users/${ride.driverId}/reviews`)}
                          style={driver}
                        >
                          <Avatar
                            size={40}
                            name={`${ride.driverName} ${ride.driverLastName}`}
                            src={ride.driverProfilePictureUrl ? `${API_HOST}${ride.driverProfilePictureUrl}` : null}
                          />
                          <div>
                            <div style={strong}>{ride.driverName} {ride.driverLastName}</div>
                            <div style={ratingLine}>
                              <Star size={12} strokeWidth={1.5} fill="currentColor" />
                              {ride.driverRating > 0 ? `${ride.driverRating.toFixed(1)} · ${t("home.driverRating")}` : t("common.noRatingsYet")}
                            </div>
                          </div>
                        </div>

                        <StatusBadge tone="success">{t("home.active")}</StatusBadge>
                      </div>

                      <div className="rf-route-row" style={routeRow}>
                        <div style={routeEnd}>
                          <div style={routeLabel}>{t("common.fromLabel")}</div>
                          <div className="rf-city" style={cityName}>{cityLabel(ride.fromCityName)}</div>
                        </div>
                        <div className="rf-route-line" style={routeLine}>
                          <span style={routeDot} />
                          <span style={routeConnector} />
                          <ArrowRight size={18} strokeWidth={1.5} color="var(--rf-coral)" />
                        </div>
                        <div style={routeEnd}>
                          <div style={routeLabel}>{t("common.toLabel")}</div>
                          <div className="rf-city" style={cityName}>{cityLabel(ride.toCityName)}</div>
                        </div>
                      </div>

                      <div className="rf-ride-facts" style={facts}>
                        <div style={fact}>
                          <div style={factLabel}>{t("common.departure")}</div>
                          <div style={factValue}>
                            {formatDate(departure)} · {formatTime(departure)}
                          </div>
                        </div>
                        <div style={fact}>
                          <div style={factLabel}>{t("home.seatsLeft")}</div>
                          <div style={factValue}>{t("home.seats", { count: ride.availableSeats })}</div>
                        </div>
                        <div style={priceBlock}>
                          <div style={price}>{ride.pricePerSeat}</div>
                          <div style={mutedSmall}>{t("common.pricePerSeat2")}</div>
                        </div>
                      </div>

                      <div style={divider} />

                      {ride.notes?.trim() && (
                        <div style={notesBox}>
                          <div style={factLabel}>{t("common.notesFromTheDriver")}</div>
                          <div style={notesText}>{ride.notes}</div>
                        </div>
                      )}

                      <div className="rf-ride-facts" style={facts}>
                        <div style={fact}>
                          <div style={factLabel}>{t("home.vehicle")}</div>
                          <div style={factValue}>
                            {[`${ride.carMake ?? ""} ${ride.carModel ?? ""}`.trim(), ride.carYear, ride.carColor].filter(Boolean).join(" · ")}
                          </div>
                        </div>

                        {ride.passengers?.length > 0 && (
                          <div style={fact}>
                            <div style={factLabel}>{t("common.passengers")}</div>
                            <div style={passengerList}>
                              {ride.passengers.map(p => (
                                <span
                                  key={p.id}
                                  onClick={() => navigate(`/users/${p.id}/reviews`)}
                                  style={passenger}
                                >
                                  <Avatar
                                    size={28}
                                    name={`${p.name} ${p.lastName}`}
                                    src={p.profilePictureUrl ? `${API_HOST}${p.profilePictureUrl}` : null}
                                  />
                                  {p.name} {p.lastName}
                                </span>
                              ))}
                            </div>
                          </div>
                        )}

                        {ride.externalPassengers?.length > 0 && (
                          <div style={fact}>
                            <div style={factLabel}>{t("common.additionalPassengers")}</div>
                            <div style={factValue}>
                              {ride.externalPassengers.map(p => `${p.name} ${p.lastName}`).join(" · ")}
                            </div>
                          </div>
                        )}
                      </div>

                      <div style={rideBottom}>
                        {request == null && ride.waitlistPosition != null && ride.availableSeats <= 0 ? (
                          <>
                            <StatusBadge tone="accent">{t("home.onWaitlist", { position: ride.waitlistPosition })}</StatusBadge>
                            <Button variant="secondary" onClick={() => handleLeaveWaitlist(ride.id)}>
                              {t("common.leaveWaitingList")}
                            </Button>
                          </>
                        ) : request == null && ride.availableSeats <= 0 ? (
                          <>
                            <span style={mutedSmall}>{t("home.thisRideIsFullJoin")}</span>
                            <Button variant="secondary" icon={Hourglass} onClick={() => handleJoinWaitlist(ride.id)}>
                              {t("home.joinWaitingList")}
                            </Button>
                          </>
                        ) : request == null ? (
                          <>
                            <span style={mutedSmall}>{t("home.sendARequestTheDriver")}</span>
                            <Button icon={ArrowUpRight} onClick={() => handleRequestSeat(ride.id)}>
                              {t("common.requestSeat")}
                            </Button>
                          </>
                        ) : (
                          <>
                            <StatusBadge tone={request.tone}>{request.label}</StatusBadge>
                            {ride.myRequestStatus === 1 && (
                              <Button variant="danger" onClick={() => handleLeaveRide(ride.id)}>
                                {t("common.leaveRide")}
                              </Button>
                            )}
                          </>
                        )}
                      </div>

                      {rideErrors[ride.id] && <div role="alert" style={errorBox}>{rideErrors[ride.id]}</div>}

                    </Card>

                  );
                })}

                <div style={pagination}>
                  <button
                    type="button"
                    className="rf-page-button"
                    disabled={page === 1}
                    onClick={() => changePage(page - 1)}
                    style={pageButton}
                  >
                    {t("home.previous")}
                  </button>

                  <span style={pageNumber}>{page}</span>

                  <button
                    type="button"
                    className="rf-page-button"
                    disabled={rides.length < 10}
                    onClick={() => changePage(page + 1)}
                    style={pageButton}
                  >
                    {t("home.next")}
                  </button>
                </div>
              </>
            )}

          </div>

        </div>

      </div>
    </div>
  );
}

// remount when the link changes, e.g. clicking a ride alert while already on this page
export default function HomePage() {
  const { search } = useLocation();

  // loaded here, not in Home, so the box doesn't disappear for a moment after every click on a route
  const [demoRoutes, setDemoRoutes] = useState([]);

  useEffect(() => {
    let active = true;
    api.get("/demo")
      .then(res => { if (active) setDemoRoutes(res.data.routes); })
      .catch(err => console.error("DEMO INFO ERROR", err));
    return () => { active = false; };
  }, []);

  return <Home key={search} demoRoutes={demoRoutes} />;
}


/* PAGE */

const checkRow = {
  display: "flex",
  alignItems: "center",
  gap: "10px",
  fontSize: "14px",
  fontWeight: 700,
  color: "var(--rf-text)",
  cursor: "pointer"
};

const checkbox = {
  width: "17px",
  height: "17px",
  margin: 0,
  accentColor: "var(--rf-coral)",
  cursor: "pointer"
};

const background = {
  minHeight: "100%",
  background: "var(--rf-page)"
};

const page_ = {
  boxSizing: "border-box",
  maxWidth: "1440px",
  margin: "0 auto",
  padding: "40px 56px 72px",
  display: "flex",
  flexDirection: "column",
  gap: "28px",
  fontFamily: "var(--rf-font)",
  color: "var(--rf-text)"
};

const eyebrow = {
  fontSize: "11px",
  fontWeight: 700,
  letterSpacing: "1.8px",
  color: "var(--rf-text-accent)"
};

const pageTitle = {
  margin: "10px 0 0",
  fontFamily: "'Inter', var(--rf-font)",
  fontSize: "40px",
  fontWeight: 600,
  lineHeight: 1.1,
  color: "var(--rf-text)"
};

const pageSubtitle = {
  margin: "10px 0 0",
  fontSize: "16px",
  lineHeight: 1.45,
  color: "var(--rf-text-secondary)"
};


/* SEARCH BAR */

const searchCard = {
  padding: "24px",
  gap: "16px"
};

const searchBar = {
  display: "flex",
  alignItems: "flex-end",
  gap: "12px"
};

const cityField = {
  position: "relative",
  flex: 1,
  minWidth: 0,
  display: "flex"
};

const suggestionsBox = {
  position: "absolute",
  top: "calc(100% + 6px)",
  left: 0,
  right: 0,
  zIndex: 10,
  padding: "6px",
  background: "var(--rf-surface)",
  border: "1px solid var(--rf-border)",
  borderRadius: "12px",
  boxShadow: "0 12px 32px rgba(50, 37, 31, 0.14)"
};

const suggestionItem = {
  padding: "10px 12px",
  borderRadius: "8px",
  fontSize: "14px",
  cursor: "pointer"
};

const swapButton = {
  flexShrink: 0,
  width: "40px",
  height: "48px",
  display: "flex",
  alignItems: "center",
  justifyContent: "center",
  padding: 0,
  border: "none",
  borderRadius: "10px",
  background: "transparent",
  color: "var(--rf-coral)",
  cursor: "pointer"
};


/* LAYOUT */

const layout = {
  display: "flex",
  alignItems: "flex-start",
  gap: "28px"
};

const sidebar = {
  width: "280px",
  flexShrink: 0,
  display: "flex",
  flexDirection: "column",
  gap: "20px"
};

const filterCard = {
  gap: "18px",
  padding: "24px"
};

const cardTitle = {
  margin: 0,
  fontSize: "20px",
  fontWeight: 700,
  lineHeight: 1.45,
  color: "var(--rf-text)"
};

const divider = {
  height: "1px",
  background: "var(--rf-border)"
};

const resetLink = {
  alignSelf: "flex-start",
  padding: 0,
  border: "none",
  borderRadius: 0,
  background: "none",
  fontFamily: "inherit",
  fontSize: "13px",
  color: "var(--rf-text-secondary)",
  cursor: "pointer"
};

const note = {
  display: "flex",
  gap: "12px",
  padding: "16px",
  borderRadius: "10px",
  background: "var(--rf-muted)",
  fontSize: "12px",
  lineHeight: 1.45,
  color: "var(--rf-text-secondary)"
};


/* RESULTS */

const results = {
  flex: 1,
  minWidth: 0,
  display: "flex",
  flexDirection: "column",
  gap: "20px"
};

const resultsHeader = {
  display: "flex",
  justifyContent: "space-between",
  alignItems: "baseline",
  gap: "12px"
};

const resultsCount = {
  fontSize: "20px",
  fontWeight: 700
};

const mutedText = {
  margin: 0,
  fontSize: "14px",
  color: "var(--rf-text-secondary)"
};

const mutedSmall = {
  fontSize: "12px",
  color: "var(--rf-text-secondary)"
};

const emptyState = {
  alignItems: "center",
  textAlign: "center",
  gap: "12px",
  padding: "40px 32px"
};

const emptyIcon = {
  width: "56px",
  height: "56px",
  display: "flex",
  alignItems: "center",
  justifyContent: "center",
  borderRadius: "12px",
  background: "var(--rf-accent-soft)"
};

const emptyText = {
  margin: 0,
  maxWidth: "360px",
  fontSize: "14px",
  lineHeight: 1.45,
  color: "var(--rf-text-secondary)"
};


/* RIDE CARD */

const rideCard = {
  gap: "22px"
};

const rideTop = {
  display: "flex",
  justifyContent: "space-between",
  alignItems: "flex-start",
  gap: "12px"
};

const driver = {
  display: "flex",
  alignItems: "center",
  gap: "12px",
  cursor: "pointer"
};

const strong = {
  fontSize: "14px",
  fontWeight: 700
};

const ratingLine = {
  display: "flex",
  alignItems: "center",
  gap: "4px",
  fontSize: "12px",
  color: "var(--rf-text-secondary)"
};

const routeRow = {
  display: "flex",
  alignItems: "center",
  gap: "20px"
};

const routeEnd = {
  flex: 1,
  minWidth: 0
};

const routeLabel = {
  fontSize: "11px",
  color: "var(--rf-text-secondary)"
};

const cityName = {
  fontSize: "27px",
  fontWeight: 700,
  lineHeight: 1.45
};

const routeLine = {
  display: "flex",
  alignItems: "center",
  gap: "6px",
  width: "112px",
  flexShrink: 0
};

const routeDot = {
  width: "7px",
  height: "7px",
  flexShrink: 0,
  borderRadius: "50%",
  border: "1.5px solid var(--rf-coral)"
};

const routeConnector = {
  flex: 1,
  height: "2px",
  background: "var(--rf-coral)"
};

const facts = {
  display: "flex",
  alignItems: "flex-end",
  gap: "24px"
};

const fact = {
  flex: 1,
  minWidth: 0,
  display: "flex",
  flexDirection: "column",
  gap: "4px"
};

const factLabel = {
  fontSize: "12px",
  color: "var(--rf-text-secondary)"
};

const factValue = {
  fontSize: "15px",
  fontWeight: 700
};

const notesBox = {
  display: "flex",
  flexDirection: "column",
  gap: "4px",
  padding: "14px 16px",
  borderRadius: "10px",
  background: "var(--rf-muted)"
};

const notesText = {
  fontSize: "14px",
  lineHeight: 1.45,
  whiteSpace: "pre-line",
  overflowWrap: "anywhere"
};

const priceBlock = {
  textAlign: "right"
};

const price = {
  fontSize: "30px",
  fontWeight: 700,
  lineHeight: 1.2
};

const passengerList = {
  display: "flex",
  flexWrap: "wrap",
  gap: "10px"
};

const passenger = {
  display: "inline-flex",
  alignItems: "center",
  gap: "6px",
  fontSize: "14px",
  fontWeight: 700,
  cursor: "pointer"
};

const rideBottom = {
  display: "flex",
  justifyContent: "space-between",
  alignItems: "center",
  flexWrap: "wrap",
  gap: "12px"
};

const errorBox = {
  padding: "12px 14px",
  borderRadius: "10px",
  background: "var(--rf-danger-soft)",
  color: "var(--rf-text-danger)",
  fontSize: "13px",
  fontWeight: 700
};


/* PAGINATION */

const pagination = {
  display: "flex",
  justifyContent: "center",
  alignItems: "center",
  gap: "16px"
};

const pageButton = {
  padding: "6px 4px",
  border: "none",
  borderRadius: 0,
  background: "none",
  fontFamily: "inherit",
  fontSize: "13px",
  color: "var(--rf-text-secondary)",
  cursor: "pointer"
};

const pageNumber = {
  width: "32px",
  height: "32px",
  display: "flex",
  alignItems: "center",
  justifyContent: "center",
  borderRadius: "8px",
  background: "var(--rf-brown)",
  color: "var(--rf-on-inverse)",
  fontSize: "13px",
  fontWeight: 700
};
