# ofertownia-candidates

Usługa kandydatów Ofertowni. Przechowuje profile kandydatów (dane osobowe, doświadczenie,
umiejętności) i ich zgody na udział w rekrutacjach.

- Kandydat odczytuje i zapisuje swój profil oraz zgody. Zapis profilu jest sprawdzany przez
  `ProfileValidator` (reguły `Required`, `MaxLength`, `PhoneFormat`, `Consents`); błędy wracają
  jako 400 z komunikatami po polsku przy polach.
- Zgody są dwie: `current_recruitment` (udział w rekrutacji, do której kandydat się zgłasza)
  i `future_recruitment` (udział w przyszłych rekrutacjach). Każda faktyczna zmiana trafia do historii
  zmian zgód.
- Inne usługi pobierają krótkie opisy kandydatów (imię i nazwisko, miasto) i adres kontaktowy.
  Adres e-mail jest zwracany tylko przy udzielonej zgodzie `current_recruitment` i profilu, który nie
  jest zanonimizowany.
- `POST /admin/retention/run` anonimizuje profile kandydatów nieaktywnych dłużej niż
  `Retention:InactiveMonths` miesięcy (domyślnie 24). Aktywność to zapis profilu albo zmiana zgody.

Stos: .NET 10, ASP.NET Core (minimal API), PostgreSQL (Dapper, FluentMigrator).

## Endpointy

| Metoda | Ścieżka | Opis |
|---|---|---|
| GET | `/health` | Stan usługi: 200, gdy baza odpowiada, 503 w przeciwnym razie |
| GET | `/candidate/profile` | Profil kandydata z nagłówka demo |
| PUT | `/candidate/profile` | Zapis profilu, opcjonalnie razem ze zgodami (`consents`) |
| GET | `/candidate/consents` | Obecny stan obu zgód |
| PUT | `/candidate/consents` | Zmiana jednej zgody |
| GET | `/internal/candidates/{id}/summary` | Imię i nazwisko, miasto, czy profil jest zanonimizowany |
| POST | `/internal/candidates/summaries` | Krótkie opisy wielu kandydatów jednym zapytaniem (do 500 identyfikatorów) |
| GET | `/internal/candidates/{id}/contact` | Adres e-mail kandydata i stan zgody `current_recruitment` |
| POST | `/admin/retention/run` | Anonimizacja nieaktywnych profili, zwraca ich liczbę |

Endpointy `/candidate/...` wymagają nagłówka `X-Demo-Candidate-Id` (bez prawdziwego logowania,
nagłówek ustawia warstwa serwerowa aplikacji webowej). Profil zanonimizowany jest dla kandydata
niedostępny (404). Endpointy `/internal/...` i `/admin/...` są dostępne w sieci wewnętrznej bez nagłówków.
Błędy mają format `application/problem+json` z polskim tytułem.
Szczegóły: `contracts/provided/openapi.yaml`.

## Struktura

| Katalog | Zawartość |
|---|---|
| `src/Ofertownia.Candidates.Api` | host, `Program.cs`, `Endpoints/` (mapowanie tras), `Handlers/` (logika endpointów) |
| `src/Ofertownia.Candidates` | walidacja profilu, zgody, retencja, repozytoria (Dapper), ładowanie danych demo |
| `src/Ofertownia.Candidates.Database` | migracje FluentMigrator (`Migrations/`) |
| `src/Ofertownia.Candidates.Contracts` | DTO żądań i odpowiedzi |
| `tests/Ofertownia.Candidates.UnitTests` | testy czystej logiki (NUnit) |
| `tests/Ofertownia.Candidates.ApiTests` | testy API: `WebApplicationFactory` + Postgres w Testcontainers |
| `seed/candidates-seed.json` | dane demo (kopia z `ofertownia-platform`, nie edytujemy ręcznie) |

## Testy

```bash
dotnet test
```

Testy API uruchamiają Postgresa w kontenerze (Testcontainers), więc Docker musi działać. Cały stos
(`compose`) nie jest potrzebny, a czas w testach daje `FakeTimeProvider`. Szybki test dymny jednego
endpointu:

```bash
dotnet test --filter Category=Smoke
```

Obraz Postgresa w testach można zmienić zmienną `OFERTOWNIA_TEST_POSTGRES_IMAGE`
(domyślnie `postgres:17-alpine`).

## Uruchomienie lokalne

Potrzebny jest Postgres z bazą `candidates` (np. ze stosu z `ofertownia-platform`).

```bash
cp .env.example .env   # uzupełnij hasło
set -a; source .env; set +a
dotnet run --project src/Ofertownia.Candidates.Api
```

Wartość `ConnectionStrings__Database` w `.env` musi być w apostrofach, bo zawiera `;`, a bez nich
`source` potnie ją na osobne polecenia.

Usługa słucha na `http://localhost:5103`. Migracje uruchamiają się przy starcie. Dane demo ładują się
tylko do pustej bazy i tylko po włączeniu:

```bash
Seed__Enabled=true Seed__DataDay=$(date -u +%F) dotnet run --project src/Ofertownia.Candidates.Api
```

## Konfiguracja

| Klucz (zmienna środowiskowa) | Znaczenie | Domyślnie |
|---|---|---|
| `ConnectionStrings__Database` | połączenie z Postgresem (Npgsql) | brak, wymagane |
| `Seed__Enabled` | ładowanie danych demo do pustej bazy przy starcie | `false` |
| `Seed__DataDay` | dzień D (`yyyy-MM-dd`), względem którego liczone są daty w danych demo | brak, wymagane przy `Seed__Enabled=true` |
| `Seed__Path` | katalog z `candidates-seed.json` względem katalogu aplikacji | `seed` |
| `Retention__InactiveMonths` | po ilu miesiącach bez aktywności profil jest anonimizowany | `24` |
| `ASPNETCORE_HTTP_PORTS` | port HTTP w kontenerze | `8080` |

## Logi

W kontenerze logi są w formacie JSON (jeden wpis w linii, czas w UTC), przy `dotnet run`
w środowisku Development w zwykłym formacie tekstowym. W logach są identyfikatory, nazwy pól i reguł,
nigdy wartości z profilu. Poziom logów można zmienić dla przestrzeni nazw, np.
`Logging__LogLevel__Ofertownia.Candidates=Debug`.

## Obraz Dockera

```bash
docker build -t ofertownia-candidates:local .
```

Obraz działa na `mcr.microsoft.com/dotnet/aspnet:10.0-alpine` jako użytkownik `app`, słucha na
porcie 8080 i zawiera katalog `seed/`. Workflow `.github/workflows/images.yml` buduje obraz dla
`linux/amd64` i `linux/arm64` i publikuje go w `ghcr.io/hculap/ofertownia-candidates`.

## Kontrakty

- `contracts/provided/openapi.yaml`: HTTP API tej usługi (OpenAPI 3.1).
- `contracts/consumed/`: kopie kontraktów innych usług. Usługa kandydatów nie woła innych usług,
  więc katalog jest pusty.

Mapa usług, zdarzeń i portów: repozytorium `ofertownia-platform`.
