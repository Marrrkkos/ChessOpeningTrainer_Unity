# Supabase einschalten

Solange `CloudConfig.cs` leer ist, sieht man in der App nichts von Konto und Cloud. Du kannst das also in Ruhe einrichten.

Passwörter und den **Secret Key** (`sb_secret_...`) nie in die App, ins Projekt oder in einen Chat schreiben. Gebraucht werden nur die Adresse und der **Publishable Key**, beide dürfen öffentlich sein.

## 1. Projekt anlegen
1. Auf https://supabase.com ein Konto anlegen und ein neues Projekt erstellen.
2. Bei der Region eine in der **EU** wählen, z. B. Frankfurt. Das steht so im Datenschutztext und lässt sich später nicht einfach ändern.

## 2. Datenbank einrichten
1. Links **SQL Editor** öffnen, den ganzen Inhalt von `schema.sql` (liegt neben dieser Datei) einfügen und ausführen.
2. Unter **Table Editor** müssen jetzt `openings` und `profiles` stehen, beide mit eingeschaltetem RLS.

## 3. Google-Anmeldung
1. In Supabase unter **Authentication > Sign In / Providers > Google** die angezeigte **Callback URL** kopieren.
2. Auf https://console.cloud.google.com ein Projekt anlegen und dort den Zustimmungsbildschirm ausfüllen (App-Name, E-Mail). Zum Testen reicht der Testmodus mit deiner eigenen Adresse als Testnutzer. Vor dem Veröffentlichen der App muss er auf „In Produktion“ stehen.
3. Einen **OAuth-Client** vom Typ **Webanwendung** erstellen (auch für die Android-App, weil die Anmeldung im Browser läuft). Unter „Autorisierte Weiterleitungs-URIs“ die Callback URL aus Schritt 1 eintragen.
4. Client-ID und Client-Schlüssel in Supabase bei Google eintragen und den Anbieter einschalten.

## 4. Rücksprung in die App erlauben
In Supabase unter **Authentication > URL Configuration > Redirect URLs** beide Adressen eintragen:

    com.markusrau.repertoireforge://auth
    http://localhost:54017/

Die erste ist für Android, die zweite für den Unity-Editor und den PC.

## 5. App verbinden
In `Assets/Scripts/Cloud/CloudConfig.cs` die zwei Werte eintragen (in Supabase unter **Project Settings > API Keys** bzw. über **Connect**):

    public const string Url = "https://xxxx.supabase.co";
    public const string PublishableKey = "sb_publishable_...";

Danach zeigt die App auf der Profilseite „Sign in with Google“ und automatisch den Datenschutztext mit Konto (`privacy_cloud.txt`).

## 6. Testen
1. Im Unity-Editor Play drücken, Profilseite, anmelden. Danach müssen deine Eröffnungen in Supabase in der Tabelle `openings` stehen.
2. Dann selbst eine APK bauen und auf dem Handy mit demselben Konto anmelden. Die Eröffnungen müssen dort auftauchen.
3. Mit einem zweiten Google-Konto anmelden: Die Eröffnungen des ersten Kontos dürfen nicht aus der Cloud kommen. Achtung: Was auf dem Gerät liegt, wird beim Anmelden ins neue Konto übernommen. Dafür also ein Gerät ohne Eröffnungen nehmen.

## Vor der Veröffentlichung
- Datenschutztext prüfen und online stellen, Auftragsverarbeitungsvertrag (DPA) mit Supabase abschließen.
- Google Play verlangt bei Apps mit Konto zusätzlich eine Webseite, über die man die Löschung des Kontos beantragen kann.
- Im Formular „Datensicherheit“ bei Google Play E-Mail, Name und Nutzerinhalte angeben.

## Kosten und Grenzen (geprüft am 15.12.2026 auf supabase.com/pricing)
- Kostenlos: 500 MB Datenbank, 50.000 aktive Nutzer im Monat. Nach einer Woche ohne Nutzung wird das Projekt pausiert.
- Pro: ab 25 $ im Monat, wird nicht pausiert.
- Pro Nutzer begrenzt die Datenbank selbst: 200 Eröffnungen, 0,2 MB je Eröffnung, 1 MB zusammen.
