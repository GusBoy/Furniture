# Сборщик событий клиента витрины (src/track). Исполняется тестами node --test:
# имя каждого теста совпадает с именем сценария (design.md, решение 16).
@storefront
Feature: Сборщик событий на витрине
  Сбор никогда не ломает страницу, учитывает режим магазина и согласие покупателя
  и отправляет только то, что описано в tracking-plan.json.

  Scenario: Старый конфиг без analytics
    Given конфиг страницы без блока analytics
    When покупатель отмечает фильтр "Color=Grey"
    Then запросов на адрес приёма нет
    And в localStorage и sessionStorage нет of_vid и of_sid

  Scenario Outline: Ничего не собирается
    Given конфиг страницы с analytics.mode "counts" и <условие>
    When покупатель отмечает фильтр "Color=Grey"
    Then запросов на адрес приёма нет

    Examples:
      | условие                          |
      | On = false                       |
      | navigator.webdriver = true       |
      | ignore=true в адресе             |
      | пустым analytics.key             |

  Scenario: Режим counts без ID
    Given конфиг страницы с analytics.mode "counts" и флаг согласия есть
    When покупатель отмечает фильтр и уходит со страницы
    Then пачка без vid и sid
    And в хранилищах браузера нет of_vid и of_sid

  Scenario: Режим full без согласия
    Given конфиг с analytics.mode "full" и флага согласия нет
    When покупатель отмечает фильтр и уходит со страницы
    Then пачка без vid и sid

  Scenario: Режим full с согласием
    Given конфиг с analytics.mode "full" и флаг согласия есть
    When покупатель отмечает фильтр и уходит со страницы
    Then пачка с vid и sid
    And при следующей загрузке страницы vid тот же

  Scenario: Отзыв согласия
    Given в localStorage есть of_vid, флага согласия нет
    When загружается список
    Then of_vid и of_sid удалены
    And пачки без vid

  Scenario: Global Privacy Control
    Given конфиг с analytics.mode "full", флаг согласия есть, globalPrivacyControl = true
    When покупатель отмечает фильтр и уходит со страницы
    Then пачка без vid и sid

  Scenario: Сессия истекает через 30 минут
    Given последнее событие сессии было 31 минуту назад
    When покупатель отмечает фильтр
    Then у пачки новый sid

  Scenario: Хранилище бросает исключение
    Given localStorage бросает исключение
    When покупатель отмечает фильтр
    Then фильтр применён
    And пачка без vid

  Scenario: Выбор и снятие фильтра
    When покупатель отмечает "Color=Grey" и через 4 секунды снимает фишку
    Then записаны filter_apply с f "Color", val "Grey", via "box", after 34
    And filter_remove с via "chip" и held_ms около 4000

  Scenario: Тупик
    When выбор "Color=Grey" и "Material=Glass" даёт 0 товаров
    Then записан zero_results с sel "Color=Grey|Material=Glass" и last "filter_apply"

  Scenario: Переход в товар
    Given выбран "Color=Grey"
    When покупатель щёлкает по 5-й карточке
    Then записан product_click с pos 5 и sel "Color=Grey" до перехода

  Scenario: Маскировка поиска
    When покупатель ищет "john@example.com sofa 1234567"
    Then в событии search term "[email] sofa [number]"

  Scenario: Поиск внутри фасета без текста
    When покупатель набирает "gre" в поиске фасета Color и ждёт 1,5 секунды
    Then записан facet_search с f "Color" и len 3 без набранного текста

  Scenario: Пачки по 20 событиям
    When происходит 21 событие подряд
    Then первая пачка из 20 событий отправлена сразу
    And вторая уходит через 5 секунд

  Scenario: Уход со страницы
    When страница скрывается (visibilitychange: hidden)
    Then все неотправленные события и list_leave ушли одной пачкой через sendBeacon с типом text/plain

  Scenario: Разные пачки, уникальные номера
    When клиент отправляет две пачки с одной страницы
    Then у них разные bid
    And номера q событий не повторяются

  Scenario: Выборка раз на сессию
    Given analytics.sample = 0.5
    When в сессии происходит 30 событий
    Then отправлены либо все 30, либо ни одного

  Scenario: Приём недоступен
    Given sendBeacon и fetch бросают исключения
    When покупатель отмечает и снимает фильтры
    Then фильтры работают
    And в журнал ошибок клиента ушло не больше одной записи

  Scenario: Только события из плана
    When покупатель проходит все действия списка
    Then каждое отправленное событие и поле есть в tracking-plan.json
