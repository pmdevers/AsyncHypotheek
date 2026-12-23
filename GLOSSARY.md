# AsyncHypotheek

Platform for advising on and arranging mortgages (hypotheken), split into domain services that exchange events.

## Language

**Adviseur**:
A **Gebruiker** holding the Adviseur role, acting through the Adviseur portal to advise **Hypotheekgevers**. Replaces the former Medewerker entity.
_Avoid_: Advisor, consultant, Medewerker, employee

**Hypotheekgever**:
A party on a **Dossier**, created by an **Adviseur**, who is applying for a mortgage. May never log in. Optionally linked to a **Klant** through `KlantSubjectId`, set only by an explicit link event after an invite is accepted.
_Avoid_: customer, borrower

**Klant**:
A **Gebruiker** holding the Klant role, using the Klant portal. Distinct from a **Hypotheekgever**; the two are related only through the optional link.
_Avoid_: Customer, Hypotheekgever (as synonym)

**Acceptant**:
A **Gebruiker** holding the Acceptant role, using the Acceptant portal.
_Avoid_: Acceptor

**Regiseur**:
The **Adviseur** (identified by Security `SubjectId`, field `RegiseurId`) who holds the right to edit a **Dossier**. Deactivating the Adviseur never moves their dossiers; reassignment is manual.
_Avoid_: Owner, Medewerker

**Dossier**:
The case file for one **Hypotheekgever**, led by a **Regiseur**, collecting their Financieringen and the offer request.
_Avoid_: Case, file

**Gebruiker**:
A person who can log in and holds one or more roles (Klant, Adviseur, Acceptant, Beheerder). Identity and credentials are managed only by the Security service.
_Avoid_: Account, login

**Profiel**:
The role-specific record a portal keeps for a **Gebruiker** holding that role (KlantProfiel, AdviseurProfiel, AcceptantProfiel), keyed by the Gebruiker's subject id. It is deactivated, not deleted, when the role is removed.
_Avoid_: User, account

**Beheerder**:
A **Gebruiker** who may assign and remove roles of other Gebruikers and deactivate them, through the admin portal.
_Avoid_: Admin, administrator

**Hoofdbeheerder**:
The single built-in **Beheerder**, defined by configuration, that always exists and cannot be changed or deactivated through the admin portal.
_Avoid_: Master admin, root, superuser

**Dossiernummer**:
The human-friendly reference number of a **Dossier**, shown to the **Adviseur** and used to find it.
_Avoid_: Dossier id, case number

**Dossierstatus**:
Where a **Dossier** stands: **Open** while no offer has been requested, **OfferteAangevraagd** once the offer request has been made.
_Avoid_: Fase, state
