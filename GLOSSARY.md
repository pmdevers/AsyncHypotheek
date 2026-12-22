# AsyncHypotheek

Platform for advising on and arranging mortgages (hypotheken), split into domain services that exchange events.

## Language

**Medewerker**:
An employee of the advisory firm, identified by name and email. Logs in through the Security service.
_Avoid_: Employee, staff member

**Adviseur**:
A **Medewerker** acting through the Adviseur portal to advise **Hypotheekgevers**.
_Avoid_: Advisor, consultant

**Hypotheekgever**:
A client of the **Adviseur** who is applying for a mortgage.
_Avoid_: Klant (that is the separate Klant portal), customer, borrower

**Dossier**:
The case file for one **Hypotheekgever**, led by a **Medewerker**, collecting their Financieringen and the offer request.
_Avoid_: Case, file

**Gebruiker**:
A person who can log in, belonging to exactly one domain: **Adviseur** (a **Medewerker**) or **Klant** (a **Hypotheekgever**). Identity is managed by the Security service.
_Avoid_: Account, login

**Dossiernummer**:
The human-friendly reference number of a **Dossier**, shown to the **Adviseur** and used to find it.
_Avoid_: Dossier id, case number

**Dossierstatus**:
Where a **Dossier** stands: **Open** while no offer has been requested, **OfferteAangevraagd** once the offer request has been made.
_Avoid_: Fase, state
