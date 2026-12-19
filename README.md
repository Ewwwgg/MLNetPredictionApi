# MLNetPredictionApi

Навчальний проєкт IT STEP: прогнозує **міцність бетону на стиск у МПа** за складом суміші та віком зразка. ASP.NET Core Web API (.NET 8), ML.NET AutoML, Swagger UI, EF Core та Microsoft SQL Server. Це демонстраційна модель, а не заміна лабораторного вимірювання.

## Дані й навчання

[Kaggle: Concrete Compressive Strength](https://www.kaggle.com/datasets/niteshyadav3103/concrete-compressive-strength). Автор оригіналу: I-Cheng Yeh, [UCI Concrete Compressive Strength](https://doi.org/10.24432/C5PK67), ліцензія першоджерела [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Заголовки CSV нормалізовано. Усі вісім вхідних полів, ціль, спосіб поділу та таблиця виміряних метрик наведені в [звіті про навчання](docs/training.md).

Навчання проведено **програмно через ML.NET AutoML**: розширення Model Builder для настільної Visual Studio не було доступне в локальному Linux-середовищі перевірки. Готова модель: [MLModel.zip](MLModel.zip). LightGBM обрано за валідаційним RMSE серед 131 спроби й п’яти алгоритмів. На 199 відкладених зразках: **R² 0,9160 · MAE 2,9853 МПа · RMSE 4,4393 МПа**.

## Локальний запуск

Потрібен SDK .NET 8. Платформа задана завданням; [.NET 8 завершив підтримку](https://dotnet.microsoft.com/en-us/download/dotnet/8.0), тому цей код призначено для навчальної демонстрації.

```sh
dotnet build MLNetPredictionApi.sln -c Release
dotnet run --project src/MLNetPrediction.Api -c Release --no-build -- --urls http://localhost:5088
```

Відкрийте [Swagger UI](http://localhost:5088/swagger). Натисніть **POST /predict → Try it out → Execute**. Запит-приклад уже заповнений. JSON також є у [data/example-request.json](data/example-request.json). Для PowerShell:

```powershell
Invoke-RestMethod http://localhost:5088/predict -Method Post -ContentType 'application/json' -InFile data/example-request.json
```

| Метод | Результат |
|---|---|
| `POST /predict` | Обчислює прогноз через `PredictionEnginePool`. Повертає `predictedStrengthMpa`, UTC-час і ID запису, якщо налаштована база. Відсутні, нечислові або позадіапазонні дані повертають `400`. |
| `GET /history` | До 10 найсвіжіших прогнозів із початковими характеристиками. Без налаштованої БД повертає `503`, а не вигадану історію. |
| `GET /health` | Перевірка доступності процесу API.  |
| `GET /swagger` | Інтерактивна документація й виконання запитів. |

Валідація вимагає всі поля, допускає нуль для шлаку, золи й суперпластифікатора, перевіряє віковий діапазон та межі компонентів, наближені до діапазонів датасету. Якщо БД налаштована, але запис не вдався, API повертає `503`, не видаючи незбережений результат за успішний. Для навчальної демонстрації обидва маршрути обмежено спільним лімітом 60 запитів на хвилину. Не використовуйте публічну історію для приватних даних: автентифікацію в цьому прикладі не передбачено.

## Увімкнути збереження прогнозів

Можна взяти наявний Microsoft SQL Server або запустити локальний SQL Server 2022 Developer через Docker Desktop. Задайте власний складний пароль (не додавайте його до Git). Введіть його приховано в окремому вікні PowerShell:

```powershell
$p = Read-Host 'Пароль локального SQL Server' -AsSecureString
$env:MSSQL_SA_PASSWORD = [System.Net.NetworkCredential]::new('', $p).Password
docker compose up -d
$cs = [System.Data.Common.DbConnectionStringBuilder]::new()
$cs['Server'] = '127.0.0.1,14339'
$cs['Database'] = 'MLNetPrediction'
$cs['User ID'] = 'sa'
$cs['Password'] = $env:MSSQL_SA_PASSWORD
$cs['Encrypt'] = 'True'
$cs['TrustServerCertificate'] = 'True'
$env:ConnectionStrings__History = $cs.ConnectionString
dotnet run --project src/MLNetPrediction.Api -c Release -- --migrate
dotnet run --project src/MLNetPrediction.Api -c Release --no-build -- --urls http://localhost:5088
```

Дочекайтеся запуску SQL Server перед командою `--migrate`. Для наявної БД встановіть лише `ConnectionStrings__History` з її параметрами й виконайте міграцію та запуск. `sa` і довіра до самопідписаного сертифіката дозволені лише для ізольованого локального контейнера. Для мережевої БД використовуйте окремого користувача і перевіряйте сертифікат. Зупинити локальну БД без видалення даних: `docker compose stop`.

## Перевірки й скриншоти

```sh
node scripts/smoke.mjs                  # режим без БД
node scripts/smoke.mjs --with-history   # окрема тестова БД; додає тестові записи
```

Сценарій перевіряє Swagger, валідацію, 12 паралельних прогнозів і, якщо ввімкнено БД, ліміт історії та порядок. Для перевірки після перезапуску API задайте `EXPECTED_HISTORY_ID` з виводу першої перевірки та запустіть `node scripts/smoke.mjs --with-history --after-restart`. `API_URL` можна встановити для іншого локального порту.

Підтверджено на реальному Microsoft SQL Server 2022 (16.0.4315.2), без емуляції: міграція повторно не змінювала схему; історія містила 10 найновіших записів і збереглася після перезапуску API. Swagger підтвердив HTTP 200 для обох маршрутів; приклад рецептури дав **40,724243 МПа**. Перевірено також окремий режим без БД і HTTP 503, коли налаштована БД недоступна. Збірка Release: 0 попереджень, 0 помилок. `dotnet publish` включив той самий архів моделі.

[Скриншоти навчання й локального API](Screenshots).

## Azure App Service Linux

[Інструкція](docs/azure.md) і [скрипт публікації](scripts/deploy-azure.sh). Azure не розгорнуто: доступна підписка і сумісний безкоштовний план не підтверджені. Платні ресурси не створювались, публічного Azure URL і скриншота немає.
