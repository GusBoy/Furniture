# События админки приложения (FilterAppWeb → POST /a). Тела запросов строит AdminEvents из FilterAppWeb — тот же файл
# подключён к сценариям. Сценарий с @net48 проверяется в FurnitureService.Checks (AdminTrackerChecks).
@admin
Feature: Как владельцы настраивают фильтры
  Действия в админке записываются без e-mail и не мешают работе админки, даже если приём недоступен.

  Scenario: Открытие с неготовыми настройками
    Given у магазина "acme" ещё нет settings.json
    When пользователь магазина открывает приложение
    Then записано "settings_viewed" с ready = false

  Scenario: Сохранение с изменением фасета
    Given у магазина "orange5" фасет "Material" отмечен
    When пользователь снимает отметку с "Material" и сохраняет
    Then записано "settings_saved" с changed = ["FiltersViewModels"]
    And в истории настроек снимок "после" без отметки "Material"
    And в снимках нет StorefrontToken и TokenExpires

  Scenario: Синонимы сверх лимита
    When пользователь сохраняет 201 группу синонимов
    Then записано "settings_save_failed" с reason = "synonyms"
    And истории настроек за это сохранение нет

  @net48 @ignore
  Scenario: Приём недоступен
    Given приём событий недоступен
    When пользователь сохраняет настройки
    Then настройки сохранены и опубликованы
    And страница ответила без ошибки

  Scenario: Пользователи без e-mail
    When два разных пользователя магазина "orange5" открывают приложение
    Then у их событий разные user_hash
    And ни в одной таблице analytics нет их e-mail

  Scenario: Ушёл, не сохранив
    Given пользователь изменил сортировку в форме
    When он закрывает вкладку
    Then записано "settings_left_unsaved"

  Scenario: Установка сразу включает сбор
    When магазин "newshop" с доменом "https://newshop.com" устанавливает приложение
    Then пачка с ключом магазина "newshop" с "https://newshop.com" записывается

  Scenario: После удаления приложения пачки магазина не пишутся
    Given магазин "newshop" с доменом "https://newshop.com" установил приложение
    When магазин "newshop" удаляет приложение
    Then в analytics.store у магазина "newshop" отмечено удаление
    And пачка с ключом магазина "newshop" с "https://newshop.com" не записывается

  Scenario: Чужой запрос без серверного ключа
    When в /a приходит событие "app_opened" магазина "orange5" без серверного ключа
    Then приём отвечает 401
    And событий админки нет
