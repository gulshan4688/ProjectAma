# Deployment

The site runs on Azure App Service and uses an Azure SQL Database. The two trust each other through a
**managed identity**: Azure itself proves to the database who the website is. So there is no database
password anywhere, not in the code, not in a setting and not in a chat.

Do the steps in this order. The site prepares its database when it starts, so the database must be ready first.

## 1. Create the database

1. Open <https://aka.ms/azuresqlhub>, find **Create a database** and press **Start free**.
2. Create a resource group named `projectama`, and name the database `ProjectAma`.
3. Create a new server. Choose a region near you, and choose **Microsoft Entra** authentication with yourself as
   the admin. If it also asks for a SQL admin password, make one and keep it in your password manager.
4. Keep **auto-pause until next month** for when the free amount is used up, so it can't cost money.
5. After it is created, open the server > **Networking**: choose **Selected networks**, press
   **Add your client IPv4 address**, tick **Allow Azure services and resources to access this server**, and save.

## 2. Create the website (still empty)

1. In the portal, create a **Web App** in the same resource group and region.
2. Publish **Code**, runtime **.NET 10 (LTS)**, system **Windows**, plan **Free F1**. Write down the app's name.
3. Open the web app > **Identity** > **System assigned**, set it to **On** and save.

## 3. Let the website into the database

Open the database > **Query editor**, continue as yourself, and run this with your web app's name:

```sql
CREATE USER [your-web-app-name] FROM EXTERNAL PROVIDER;
ALTER ROLE db_datareader ADD MEMBER [your-web-app-name];
ALTER ROLE db_datawriter ADD MEMBER [your-web-app-name];
ALTER ROLE db_ddladmin ADD MEMBER [your-web-app-name];
```

`db_ddladmin` lets the site create its tables when a new version starts.

## 4. Add the settings and publish

In the web app, open **Settings > Environment variables > App settings** and add:

| Name | Value |
|---|---|
| `ConnectionStrings__DefaultConnection` | `Server=tcp:your-server.database.windows.net,1433;Database=ProjectAma;Authentication=Active Directory Default;Encrypt=True;Connect Timeout=60` |
| `Claude__ApiKey` | your Claude API key. Leave it out to keep AI help off. |

Two underscores mean one level in `appsettings.json`: `Claude__ApiKey` is `Claude:ApiKey`.
The API key is a secret: type it only into this Azure page, never into a file of this repository.

Anyone can register on the public site and use your Claude key, up to 20 answers an hour for each user.
Set a monthly spend limit in the Claude Console before you share the link.

Under **Settings > Configuration > General settings**, switch on **HTTPS Only**.

Then in Visual Studio: right-click **ProjectAma.Web > Publish > Azure > Azure App Service (Windows)**, sign in,
choose the web app you created, press **Finish** and then **Publish**.

You can also upload a zip instead: run `dotnet publish ProjectAma.Web -c Release -o publish`, zip the **contents** of
the `publish` folder, and choose the zip in the web app under **Deployment Center > Manual Deployment > Publish files**.

The first start creates all tables and adds the 916 questions. Later versions apply their new migrations the same
way. To run migrations yourself instead, set `Database__PrepareOnStartup` to `false`.

### Publish by itself after a push

Every push to `development` goes live once all tests have passed. The file
`.github/workflows/development_projectama-4688.yml` does that, and the **Actions** tab on GitHub shows how far it is.

Azure made the file and the connection: web app > **Deployment Center > Settings**, source **GitHub**, this repository,
branch `development`, authentication type **User-assigned identity**. No password is stored.
The test step was added by hand. If you save the Deployment Center again, check that it is still there.

## 5. Check it

1. Open `/health`. It answers `Healthy` when the site can reach the database.
2. Register, tick a box, log out, log in again. The tick must still be there.

## Limits against bots

One address can create 10 accounts an hour and try to log in 30 times in 10 minutes. The whole site takes 200 new
accounts a day. To change a number, add `Limits__SignUpsPerHour`, `Limits__LoginsPerTenMinutes` or
`Limits__SignUpsPerDay` to the web app's environment variables. The counting starts again when the site restarts.

## What the free plans mean

- The free database sleeps after 15 minutes without visitors, and the free website sleeps too. The first visit after
  that can take a minute.
- The free website gets 60 minutes of processor time a day. After that it stops until the next day.

## On a Linux host or behind a proxy

Set `ASPNETCORE_FORWARDEDHEADERS_ENABLED` to `true`, so the site knows the visitor came over HTTPS.
