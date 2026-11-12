# Zgody kandydata

Notatka z 2026-10-08, po dodaniu adresu kontaktowego dla innych usług.

- Są dwa rodzaje zgód: `current_recruitment` (udział w rekrutacji, do której kandydat się zgłasza)
  i `future_recruitment` (udział w przyszłych rekrutacjach).
- Tabela `consents` trzyma obecny stan: jeden wiersz na kandydata i rodzaj zgody. Brak wiersza znaczy,
  że kandydat nigdy tej zgody nie ustawiał, i liczy się jak zgoda nieudzielona (`granted: false`,
  `changedAt: null`).
- Każda faktyczna zmiana zapisuje nowy stan, dopisuje wiersz do `consent_changes` i ustawia
  `last_activity_at` kandydata. Wysłanie tej samej wartości co obecna niczego nie zapisuje.
- Zgody zmienia `PUT /candidate/consents` (jedna zgoda) albo `PUT /candidate/profile` z polem `consents`.
  Obie drogi przechodzą przez `ConsentsRepository.ApplyAsync`, więc działają tak samo.
- `GET /internal/candidates/{id}/contact` zwraca e-mail tylko przy udzielonej zgodzie `current_recruitment`
  i profilu, który nie jest zanonimizowany. W pozostałych przypadkach `email` jest `null`, a `consentActive`
  pokazuje sam stan zgody.
