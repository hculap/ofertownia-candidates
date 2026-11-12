# Dane demo i dzień D

Notatka z 2026-10-23, po pierwszym uruchomieniu obrazu na wspólnym środowisku demo.

- `seed/candidates-seed.json` jest kopią pliku z `ofertownia-platform` (`seed/out/`). Nie poprawiamy go
  ręcznie, tylko kopiujemy nową wersję.
- Daty w pliku mają postać `D<±dni>T<GG>:<MM>`, czyli dzień D o północy UTC plus przesunięcie.
  Dzień D podajemy przy starcie: `Seed__DataDay=yyyy-MM-dd`. Bez niego, przy `Seed__Enabled=true`,
  usługa nie wystartuje.
- Ładowanie działa tylko na pustej bazie (brak wierszy w `candidates`) i w jednej transakcji. Żeby wczytać
  dane od nowa z innym dniem D, trzeba usunąć bazę i uruchomić usługę ponownie.
- Kandydaci z pliku (2001–2150) są wstawiani z identyfikatorami wprost. Identyfikatory nowych wierszy
  zaczynają się od 5001, więc nie zderzają się z danymi demo.
- W pliku nie ma czasu ostatniej zmiany profilu, więc `updated_at` dostaje najpóźniejszą datę rekordu
  (utworzenie, ostatnia aktywność albo anonimizacja).
