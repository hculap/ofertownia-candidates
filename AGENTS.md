# ofertownia-candidates

Usługa kandydatów: profil kandydata, jego zgody na udział w rekrutacjach, krótkie opisy i adres
kontaktowy dla innych usług oraz anonimizacja nieaktywnych profili. Mapa usług, zdarzeń i portów:
repozytorium `ofertownia-platform`.

## Kontrakty
- `contracts/provided/`: to, co ta usługa udostępnia (HTTP i zdarzenia).
- `contracts/consumed/`: kopie kontraktów innych usług, z których korzystamy.

## Budowanie i testy
- `dotnet build`
- `dotnet test` (testy API uruchamiają Postgresa przez Testcontainers, więc Docker musi działać)

## Zasady
- Nie zmieniaj plików w `contracts/consumed/`. To kopie, źródłem jest usługa, która je udostępnia.
- Migracje tylko dodające: nowa migracja zamiast zmiany istniejącej, bez usuwania kolumn i tabel.
- Bez danych osobowych w logach (imię, nazwisko, e-mail, telefon, treść listu): logujemy identyfikatory.
- Każda zmiana z testem albo z opisanym powodem, dlaczego testu nie ma.
- Nie czytaj plików `.env`.
