# NotesAPI

REST API do zarzadzania prywatnymi notatkami.

## Technologie

- ASP.NET Core 8
- Entity Framework Core 8
- SQLite
- JWT

## Uruchomienie

Otworz NotesAPI.sln w Visual Studio lub wykonaj:

    dotnet run

Migracje zostana zastosowane automatycznie.

## Endpointy

| Metoda | Endpoint | Opis |
|---|---|---|
| POST | /register | Rejestracja |
| POST | /login | Logowanie |
| GET | /notes | Lista notatek |
| GET | /notes/{id} | Pobranie notatki |
| POST | /notes | Dodanie notatki |
| PUT | /notes/{id} | Edycja notatki |
| DELETE | /notes/{id} | Usuniecie notatki |

## Autoryzacja

Operacje na notatkach wymagaja naglowka Authorization
z tokenem Bearer JWT.

Uzytkownik ma dostep tylko do wlasnych notatek.
Token jest wazny przez godzine lub do restartu aplikacji.

## Testy

W trybie Development otworz http://localhost:5194/

Testy rejestruja konta o stalych adresach e-mail,
dlatego wymagaja pustej bazy danych.

Aby wykonac kolejny test na osobnej, nowej bazie,
uruchom w PowerShell:

    $env:ConnectionStrings__Notes = "Data Source=test-$([guid]::NewGuid()).db"
    dotnet run --launch-profile NotesAPI

Po uruchomieniu otworz strone testowa.
