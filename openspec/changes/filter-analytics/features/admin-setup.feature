# События админки приложения (FilterAppWeb → POST /a).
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
