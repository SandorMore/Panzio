import { useEffect, useRef, useState } from "react";
import { useMutation, useQuery } from "@tanstack/react-query";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { zodResolver } from "@hookform/resolvers/zod";
import {
  ArrowDown,
  ArrowRight,
  ArrowUpRight,
  Check,
  Compass,
  Leaf,
  Sparkles,
  Star,
} from "lucide-react";
import { useNavigate } from "react-router";
import api, { getApiError } from "../lib/api";
import { formatPrice } from "../lib/format";
import { InlineError, PageLoader, SectionHeading } from "../components/Ui";
import type { PagedResult, Room, Review } from "../types";

const photos = [
  "https://images.unsplash.com/photo-1611892440504-42a792e24d32?auto=format&fit=crop&w=1100&q=85",
  "https://images.unsplash.com/photo-1566665797739-1674de7a421a?auto=format&fit=crop&w=1100&q=85",
  "https://images.unsplash.com/photo-1590490360182-c33d57733427?auto=format&fit=crop&w=1100&q=85",
  "https://images.unsplash.com/photo-1571896349842-33c89424de2d?auto=format&fit=crop&w=1100&q=85",
];

const searchSchema = z
  .object({
    checkInDate: z.string().min(1, "Válassz érkezési dátumot."),
    checkOutDate: z.string().min(1, "Válassz távozási dátumot."),
    numberOfGuests: z.coerce.number().min(1).max(10),
  })
  .refine((value) => value.checkOutDate > value.checkInDate, {
    path: ["checkOutDate"],
    message: "A távozás napja legyen az érkezés után.",
  });

type SearchValues = z.output<typeof searchSchema>;

function NatureSeal({ className }: { className: string }) {
  return (
    <div className={`nature-seal ${className}`} aria-hidden="true">
      <span className="seal-orbit" />
      <span className="seal-center">
        <Leaf size={19} />
        <strong>KISLIGET</strong>
        <small>ERDŐSZÉLI PIHENÉS</small>
      </span>
    </div>
  );
}

function localDateAfter(days: number) {
  const date = new Date();
  date.setDate(date.getDate() + days);
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, "0")}-${String(date.getDate()).padStart(2, "0")}`;
}

export default function HomePage() {
  const navigate = useNavigate();
  const revealRoot = useRef<HTMLDivElement>(null);
  const [availableRooms, setAvailableRooms] = useState<Room[] | null>(null);
  const [searchValues, setSearchValues] = useState<SearchValues | null>(null);
  const [searchError, setSearchError] = useState("");

  useEffect(() => {
    const root = revealRoot.current;
    if (!root || window.matchMedia("(prefers-reduced-motion: reduce)").matches)
      return;

    const elements = root.querySelectorAll<HTMLElement>(
      "[data-reveal], [data-reveal-stagger]",
    );
    if (!elements.length || !("IntersectionObserver" in window)) return;

    const observer = new IntersectionObserver(
      (entries) => {
        entries.forEach((entry) => {
          if (entry.isIntersecting) {
            entry.target.classList.add("is-visible");
            observer.unobserve(entry.target);
          }
        });
      },
      { threshold: 0.12, rootMargin: "0px 0px -32px 0px" },
    );

    root.classList.add("reveal-ready");
    elements.forEach((element) => observer.observe(element));

    return () => {
      observer.disconnect();
      root.classList.remove("reveal-ready");
    };
  }, []);

  const {
    data: roomPage,
    isLoading: roomsLoading,
    error: roomError,
  } = useQuery({
    queryKey: ["public-rooms"],
    queryFn: async () =>
      (
        await api.get<PagedResult<Room>>("/rooms", {
          params: { page: 1, pageSize: 100 },
        })
      ).data,
  });
  const rooms = roomPage?.items.filter((room) => room.isActive) ?? [];
  const {
    data: reviews = [],
    error: reviewsError,
    isLoading: reviewsLoading,
  } = useQuery({
    queryKey: ["public-reviews"],
    queryFn: async () => (await api.get<Review[]>("/reviews")).data,
  });
  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm<z.input<typeof searchSchema>, unknown, SearchValues>({
    resolver: zodResolver(searchSchema),
    defaultValues: {
      checkInDate: localDateAfter(7),
      checkOutDate: localDateAfter(9),
      numberOfGuests: 2,
    },
  });

  const searchMutation = useMutation({
    mutationFn: async (values: SearchValues) => {
      const response = await api.get<Room[]>("/rooms/available", {
        params: {
          checkInDate: values.checkInDate,
          checkOutDate: values.checkOutDate,
          numberOfGuests: values.numberOfGuests,
        },
      });
      return response.data;
    },
    onSuccess: (rooms, values) => {
      setAvailableRooms(rooms);
      setSearchValues(values);
      setSearchError("");
      document
        .getElementById("szobak")
        ?.scrollIntoView({ behavior: "smooth", block: "start" });
    },
    onError: (error) =>
      setSearchError(
        getApiError(error, "Most nem sikerült elérni a foglalási rendszert."),
      ),
  });

  const onSearch = (values: SearchValues) => {
    setSearchError("");
    searchMutation.mutate(values);
  };

  const chooseRoom = (roomId: number) => {
    if (!searchValues) return;
    const params = new URLSearchParams({
      roomId: String(roomId),
      checkInDate: searchValues.checkInDate,
      checkOutDate: searchValues.checkOutDate,
      numberOfGuests: String(searchValues.numberOfGuests),
    });
    navigate(`/foglalas?${params}`);
  };

  const searchByRoom = (room: Room) => {
    const values: SearchValues = {
      checkInDate: localDateAfter(7),
      checkOutDate: localDateAfter(9),
      numberOfGuests: Math.min(room.capacity, 2),
    };
    searchMutation.mutate(values);
    setSearchValues(values);
  };

  const averageRating = reviews.length
    ? reviews.reduce((sum, review) => sum + review.rating, 0) / reviews.length
    : null;

  return (
    <div className="home-page" ref={revealRoot}>
      <section className="hero" id="hero">
        <div className="hero-image" />
        <div className="hero-content page-container">
          <div className="hero-copy">
            <div className="hero-kicker">
              <span /> Természetközeli pihenés
            </div>
            <h1>
              A pihenés,
              <br />
              ami tényleg <em>rólad</em> szól.
            </h1>
            <p className="hero-description">
              Egy nyugodt kis panzió az erdő szélén. Friss levegő, lassú
              reggelek és egy hely, ahová jó megérkezni.
            </p>
            <a href="#szobak" className="hero-discover">
              Fedezd fel a panziót <ArrowDown size={16} />
            </a>
          </div>
          <div className="hero-caption">
            <span className="caption-line" />
            <span>
              Elbújni a világ elől.
              <br />
              Megérkezni önmagadhoz.
            </span>
          </div>
          <NatureSeal className="hero-seal" />
          <div className="hero-pagination">
            <span>01</span>
            <i />
            <span>03</span>
          </div>
        </div>

        <div className="booking-search page-container" id="foglalas">
          <div className="search-intro">
            <span className="eyebrow">Tervezd meg a pihenést</span>
            <strong>
              Találd meg a<br />
              szabad szobád
            </strong>
          </div>
          <form onSubmit={handleSubmit(onSearch)} className="search-form">
            <label className="search-field">
              <span>Érkezés</span>
              <input
                aria-label="Érkezés"
                type="date"
                min={localDateAfter(0)}
                {...register("checkInDate")}
              />
              {errors.checkInDate && (
                <small className="field-error">
                  {errors.checkInDate.message}
                </small>
              )}
            </label>
            <label className="search-field">
              <span>Távozás</span>
              <input
                aria-label="Távozás"
                type="date"
                min={localDateAfter(1)}
                {...register("checkOutDate")}
              />
              {errors.checkOutDate && (
                <small className="field-error">
                  {errors.checkOutDate.message}
                </small>
              )}
            </label>
            <label className="search-field search-guests">
              <span>Vendégek</span>
              <select
                aria-label="Vendégek száma"
                {...register("numberOfGuests")}
              >
                {[1, 2, 3, 4, 5, 6].map((number) => (
                  <option value={number} key={number}>
                    {number} {number === 1 ? "vendég" : "vendég"}
                  </option>
                ))}
              </select>
            </label>
            <button
              type="submit"
              className="button button-green search-submit"
              disabled={searchMutation.isPending}
            >
              {searchMutation.isPending ? "Keresés…" : "Szabad szobák"}{" "}
              <ArrowRight size={17} />
            </button>
          </form>
          {searchError && (
            <div className="search-error">
              <InlineError message={searchError} />
            </div>
          )}
        </div>
      </section>

      <section className="intro-section page-container" data-reveal>
        <div className="intro-image-wrap">
          <img
            src="https://images.unsplash.com/photo-1510798831971-661eb04b3739?auto=format&fit=crop&w=1150&q=85"
            alt="Erdőszéli, otthonos vidéki pihenőhely"
            className="intro-image"
          />
          <NatureSeal className="image-seal" />
        </div>
        <div className="intro-copy">
          <span className="eyebrow">A Kisliget története</span>
          <h2>
            Nem kell messzire menni,
            <br />
            hogy <em>hazatalálj.</em>
          </h2>
          <div className="leaf-divider" aria-hidden="true">
            <span />
            <Leaf size={13} />
            <span />
          </div>
          <p>
            A hétköznapok zajától távol vár egy hely, ahol semmit sem kell
            siettetni. Reggel a madarak ébresztenek, az asztalra friss kávé
            kerül, a nap pedig úgy alakul, ahogy neked jó.
          </p>
          <p>
            Gondosan berendezett szobáinkban a természet egyszerű szépsége
            találkozik az otthon kényelmével. Hozd magaddal azt, akivel jó
            együtt lenni — a többit bízd ránk.
          </p>
          <a href="#elmenyek" className="text-link">
            Ismerd meg a Kisligetet <ArrowUpRight size={16} />
          </a>
          <div className="intro-signature">
            <span className="signature-script">Várunk szeretettel</span>
            <span className="signature-name">A Kisliget csapata</span>
          </div>
        </div>
      </section>

      <section className="rooms-section section-pad" id="szobak" data-reveal>
        <div className="page-container">
          <div className="rooms-header">
            <SectionHeading
              eyebrow={
                availableRooms
                  ? "Szabad szobák a választott időszakra"
                  : "Találd meg a saját kuckód"
              }
              title={
                availableRooms
                  ? "Ezek a szobák várnak rád."
                  : "Minden szoba egy kis történet."
              }
              description={
                availableRooms && searchValues
                  ? `${searchValues.checkInDate} – ${searchValues.checkOutDate} · ${searchValues.numberOfGuests} vendég`
                  : `${rooms.length} különálló, aktív szoba közül választhatsz.`
              }
            />
            {availableRooms && (
              <button
                type="button"
                className="outline-button"
                onClick={() => {
                  setAvailableRooms(null);
                  setSearchValues(null);
                }}
              >
                Összes aktív szoba
              </button>
            )}
          </div>

          {!availableRooms && roomsLoading ? (
            <PageLoader label="Szobáink betöltése…" />
          ) : !availableRooms && roomError ? (
            <InlineError
              message={getApiError(
                roomError,
                "A szobák most nem érhetők el. Próbáld újra később.",
              )}
            />
          ) : availableRooms ? (
            availableRooms.length ? (
              <div className="room-grid">
                {availableRooms.map((room, index) => (
                  <article className="room-card" key={room.id}>
                    <div className="room-photo-wrap">
                      <img
                        src={photos[index % photos.length]}
                        alt={`${room.roomTypeName} szoba`}
                        className="room-photo"
                      />
                      <span className="photo-tag">
                        <Leaf size={13} /> {room.roomTypeName}
                      </span>
                    </div>
                    <div className="room-card-content">
                      <div className="room-title-row">
                        <div>
                          <span className="room-number">
                            {String(room.number).padStart(3, "0")}
                          </span>
                          <h3>{room.roomTypeName}</h3>
                        </div>
                        <span className="room-price">
                          {formatPrice(room.pricePerNight)}
                          <small> / éj</small>
                        </span>
                      </div>
                      <div className="room-meta">
                        <span>{room.capacity} főig</span>
                        <span>·</span>
                        <span>{room.floor}. emelet</span>
                      </div>
                      <button
                        className="text-link room-select"
                        type="button"
                        onClick={() => chooseRoom(room.id)}
                      >
                        Ezt választom <ArrowRight size={16} />
                      </button>
                    </div>
                  </article>
                ))}
              </div>
            ) : (
              <div className="empty-rooms">
                <span className="empty-icon">
                  <Compass size={23} />
                </span>
                <h3>Erre az időszakra most nincs szabad szobánk.</h3>
                <p>
                  Próbálj meg másik dátumot választani — hátha akkor nálunk
                  pihenhetsz.
                </p>
                <button
                  className="outline-button"
                  type="button"
                  onClick={() => {
                    setAvailableRooms(null);
                    document
                      .getElementById("foglalas")
                      ?.scrollIntoView({ behavior: "smooth" });
                  }}
                >
                  Dátum módosítása
                </button>
              </div>
            )
          ) : rooms.length ? (
            <div className="room-grid">
              {rooms.map((room, index) => (
                <article className="room-card" key={room.id}>
                  <div className="room-photo-wrap">
                    <img
                      src={photos[index % photos.length]}
                      alt={`${room.roomTypeName}, ${room.number}. szoba`}
                      className="room-photo"
                    />
                    <span className="photo-tag">
                      <Leaf size={13} /> {room.number}. szoba
                    </span>
                  </div>
                  <div className="room-card-content">
                    <div className="room-title-row">
                      <div>
                        <span className="room-number">
                          {String(room.number).padStart(3, "0")}
                        </span>
                        <h3>{room.roomTypeName}</h3>
                      </div>
                      <span className="room-price">
                        {formatPrice(room.pricePerNight)}
                        <small> / éj</small>
                      </span>
                    </div>
                    <div className="room-meta">
                      <span>{room.capacity} főig</span>
                      <span>·</span>
                      <span>{room.floor}. emelet</span>
                    </div>
                    <button
                      className="text-link room-select"
                      type="button"
                      onClick={() => searchByRoom(room)}
                    >
                      Megnézem a szabad szobákat <ArrowRight size={16} />
                    </button>
                  </div>
                </article>
              ))}
            </div>
          ) : (
            <div className="reviews-empty">Jelenleg nincs aktív szobánk.</div>
          )}
        </div>
      </section>

      <section className="experience-section" id="elmenyek" data-reveal>
        <div className="experience-top page-container">
          <SectionHeading
            eyebrow="Több, mint egy szállás"
            title="Kisliget-pillanatok."
            description="Apró örömök, amikből aztán a legszebb emlékek lesznek."
          />
          <a className="text-link" href="#foglalas">
            Elindulok pihenni <ArrowRight size={16} />
          </a>
        </div>
        <div className="experience-grid page-container" data-reveal-stagger>
          <article className="experience-card experience-large">
            <img
              src="https://images.unsplash.com/photo-1445019980597-93fa8acb246c?auto=format&fit=crop&w=1200&q=85"
              alt="Hangulatos panzió a természet ölelésében"
            />
            <div className="experience-overlay">
              <span>01 / PIHENÉS</span>
              <h3>
                Lassú reggelek,
                <br />
                friss levegő.
              </h3>
            </div>
          </article>
          <article className="experience-card">
            <img
              src="https://images.unsplash.com/photo-1517248135467-4c7edcad34c4?auto=format&fit=crop&w=900&q=85"
              alt="Közös vacsora és helyi ízek"
            />
            <div className="experience-overlay">
              <span>02 / ÍZEK</span>
              <h3>
                Helyi ízek,
                <br />
                szívből tálalva.
              </h3>
            </div>
          </article>
          <article className="experience-card">
            <img
              src="https://images.unsplash.com/photo-1470770841072-f978cf4d019e?auto=format&fit=crop&w=900&q=85"
              alt="Kiránduló ösvény az erdőben"
            />
            <div className="experience-overlay">
              <span>03 / KALAND</span>
              <h3>
                Az erdő ott
                <br />
                kezdődik kint.
              </h3>
            </div>
          </article>
        </div>
      </section>

      <section className="quote-section" data-reveal>
        <div className="quote-mark">“</div>
        <div className="quote-content">
          <span className="eyebrow">Kedves szavak, amik velünk maradnak</span>
          {reviews.length ? (
            <>
              <blockquote>
                „
                {reviews[0].comment ||
                  "Nagyon jól éreztük magunkat, biztosan visszatérünk."}
                ”
              </blockquote>
              <div className="quote-author">
                <span className="avatar">
                  {reviews[0].guestName
                    .split(" ")
                    .map((part) => part[0])
                    .slice(0, 2)
                    .join("")}
                </span>
                <span>
                  <strong>{reviews[0].guestName}</strong>
                  <small>
                    {new Date(reviews[0].createdAt).toLocaleDateString(
                      "hu-HU",
                      { year: "numeric", month: "long" },
                    )}
                  </small>
                </span>
                <span className="quote-stars">
                  {"★".repeat(reviews[0].rating)}
                  {"☆".repeat(5 - reviews[0].rating)}
                </span>
              </div>
            </>
          ) : (
            <>
              <blockquote>
                „A legszebb pihenés néha csak annyi, hogy végre van időd megélni
                a pillanatot.”
              </blockquote>
              <div className="quote-author quote-house">
                <span className="avatar">
                  <Leaf size={17} />
                </span>
                <span>
                  <strong>A Kisliget filozófiája</strong>
                  <small>Természetközeli feltöltődés</small>
                </span>
              </div>
            </>
          )}
        </div>
        <div className="quote-rating">
          {averageRating === null ? (
            <>
              <strong>♥</strong>
              <span>NYUGALOM</span>
              <small>személyes vendéglátás</small>
            </>
          ) : (
            <>
              <strong>{averageRating.toFixed(1)}</strong>
              <span>★★★★★</span>
              <small>{reviews.length} vendégértékelés</small>
            </>
          )}
        </div>
      </section>

      <section
        className="reviews-section section-pad"
        id="velemenyek"
        data-reveal
      >
        <div className="page-container">
          <div className="reviews-header">
            <SectionHeading
              eyebrow="Vendégeink szemével"
              title="Jó helyen vagy."
              description="A legszebb visszajelzés az, amikor valaki újra visszatér."
            />
            {averageRating !== null && (
              <div className="review-summary">
                <span className="review-stars">
                  {"★".repeat(Math.round(averageRating))}
                  {"☆".repeat(5 - Math.round(averageRating))}
                </span>
                <strong>{averageRating.toFixed(1)} / 5</strong>
                <small>vendégeink értékelése</small>
              </div>
            )}
          </div>
          {reviewsLoading ? (
            <PageLoader label="Vendégértékelések betöltése…" />
          ) : reviewsError ? (
            <InlineError
              message={getApiError(
                reviewsError,
                "Az értékelések most nem érhetők el.",
              )}
            />
          ) : reviews.length ? (
            <div className="review-grid">
              {reviews.slice(0, 3).map((review) => (
                <article className="review-card" key={review.id}>
                  <span className="review-stars">
                    {"★".repeat(review.rating)}
                    {"☆".repeat(5 - review.rating)}
                  </span>
                  <p>
                    {review.comment
                      ? `“${review.comment}”`
                      : "Vendégértékelés pontszámmal, szöveges visszajelzés nélkül."}
                  </p>
                  <div className="review-person">
                    <span className="avatar">
                      {review.guestName
                        .split(" ")
                        .map((part) => part[0])
                        .slice(0, 2)
                        .join("")}
                    </span>
                    <span>
                      <strong>{review.guestName}</strong>
                      <small>
                        {new Date(review.createdAt).toLocaleDateString(
                          "hu-HU",
                          { year: "numeric", month: "long" },
                        )}
                      </small>
                    </span>
                  </div>
                </article>
              ))}
            </div>
          ) : (
            <div className="reviews-empty">
              Az első vendégélmények még gyűlnek — hamarosan itt olvashatod
              őket.
            </div>
          )}
        </div>
      </section>

      <section className="closing-cta" data-reveal>
        <div className="closing-ornament">
          <Sparkles size={18} />
        </div>
        <span className="eyebrow">A következő emlék már vár</span>
        <h2>
          Hagyd magad mögött
          <br />a hétköznapokat.
        </h2>
        <p>Mi gondoskodunk a nyugalomról. Neked csak meg kell érkezned.</p>
        <a href="#foglalas" className="button button-cream">
          Megnézem a szabad szobákat <ArrowRight size={16} />
        </a>
        <div className="closing-ribbon">
          <Leaf size={14} /> Természetközeli pihenés
        </div>
      </section>

      <div className="trust-strip page-container" data-reveal>
        <span>
          <Check size={15} /> Közvetlen foglalás
        </span>
        <span>
          <Star size={15} /> Személyes vendéglátás
        </span>
        <span>
          <Leaf size={15} /> Természetközeli pihenés
        </span>
        <span>
          <Sparkles size={15} /> Apró figyelmességek
        </span>
      </div>
    </div>
  );
}
