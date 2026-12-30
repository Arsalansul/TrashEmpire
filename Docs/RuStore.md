# Trash Empire для RuStore

Откройте Android-копию в Unity 6000.3.28f1, проверьте платформу Android и Android Scripting Define Symbols. Если Unity была открыта во время правки ProjectSettings, проверьте настройки после перезапуска.

По умолчанию используются `RUSTORE;PAY_NONE;ADS_NONE`, ARM64, IL2CPP. Предварительный package ID — `com.arsalansul.trashempire`. До регистрации приложения сверьте его с издателем. Для обновлений сохраняйте package ID и ключ подписи, увеличивайте Bundle Version Code.

## Сборка

В меню Tools → Trash Empire → RuStore выберите Development APK для отладки, Signed APK (Demo Ads) для подписанного теста с двумя демоблоками или Signed APK (Release) для публикации. Оба подписанных варианта используют ключ из Publishing Settings и собираются без Development Build. Файлы signed-demo-ads предназначены только для тестов. Результат появится в Builds/RuStore. Сборщик включает Addressables на время сборки. Для релиза проверьте иконку, версию, ориентацию экрана, ключ и псевдоним. Не сохраняйте пароли и keystore в репозитории.

## Монетизация

Устанавливайте только используемые SDK. Закройте редактор и выполните из корня Android-копии с Python 3.9+ команду для выбранной конфигурации. Установщик использует локальные архивы, устанавливает EDM4U и добавляет ссылки в TrashEmpire.Game.asmdef.

| Функции | Команда | Android Scripting Define Symbols |
| --- | --- | --- |
| Без SDK | Не требуется | RUSTORE;PAY_NONE;ADS_NONE |
| Покупки | py Tools/RuStore/install.py --pay | RUSTORE;PAY_RUSTORE;ADS_NONE |
| Реклама | py Tools/RuStore/install.py --ads | RUSTORE;PAY_NONE;ADS_YANDEX_MOBILE |
| Обе | py Tools/RuStore/install.py --pay --ads | RUSTORE;PAY_RUSTORE;ADS_YANDEX_MOBILE |

В Unity дождитесь импорта, выберите Assets → External Dependency Manager → Android Resolver → Force Resolve. Нужен доступ к Maven. После настройки укажите символы из таблицы. Отключение символа отключает адаптер, установленные нативные библиотеки при этом остаются в проекте. Для сборки без SDK используйте исходную конфигурацию до установки.

### RuStore Pay 11.3.0

В Window → RuStoreSDK → Settings → PayClient задайте consoleApplicationId из консоли, уникальный deeplinkScheme и точку входа GameActivity в соответствии с Android Player Settings. Настройте манифест по [руководству RuStore](https://www.rustore.ru/help/en/sdk/pay/unity/11-3-0). Проверьте возврат из платёжного приложения и холодный старт.

В консоли создайте расходуемые coins_small, coins_large и постоянные starter, remove_interstitials. Включите учёт выдачи для расходуемых товаров. Адаптер принимает только CONFIRMED и для монет только PENDING. Проверка клиентская через SDK. Серверной проверки и облачной синхронизации нет. Восстановление выполняется при старте. Песочница разрешена только в Development Build. Перед релизным тестом очистите тестовые данные на отдельном устройстве.

### Яндекс Mobile Ads Lite 8.8.0

Создайте Assets/Game/Resources/MobileAdUnits.json. Для тестовой сборки можно использовать демоблоки.

~~~json
{"rewarded":"demo-rewarded-yandex","interstitial":"demo-interstitial-yandex"}
~~~

Для релиза укажите два рабочих ID РСЯ. SDK включает AppMetrica. До публикации проверьте настройки сбора данных, возрастную аудиторию, согласия и сведения в карточке магазина. [Пакет SDK](https://github.com/yandexmobile/yandex-ads-unity-plugin/releases/tag/8.8.0).

## Проверка на устройстве

- Проверьте запуск в авиарежиме, управление касаниями и паузу. Сверните игру, завершите процесс и проверьте восстановление прогресса и языка.
- Проверьте возврат после сна и повторное открытие. Время привязано к UTC телефона при старте и elapsedRealtime во время сессии. Смена часов между запусками не защищена.
- Проверьте закрытие ролика без бонуса и полный просмотр с одной наградой. Убедитесь, что при ошибке показа звук и управление возвращаются.
- Проверьте отмену, успешный платёж, прерывание между списанием и выдачей, повторное восстановление, сохранность постоянных покупок после переустановки и отсутствие повторного начисления монет.
