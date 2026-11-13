# Spec Delta

## Purpose

Как клиент фильтров на витрине находит и упорядочивает товары на странице поиска по файлу всех товаров магазина: по словам, началам слов, с прощением опечаток, с весами полей и синонимами мерчанта. Сюда же входит событие о поиске, которое получает аналитика магазина.

## ADDED Requirements

### Requirement: Search matches words in any order
На странице поиска клиент SHALL делить запрос на слова, без учёта регистра и знаков препинания, и находить товар, если слова запроса есть в его названии, SKU, бренде, категории или характеристиках. Порядок слов в запросе и в товаре MUST NOT влиять на то, найден ли товар.

#### Scenario: Words in another order
- **WHEN** покупатель ищет `king bed`, а товар называется `Bed, King, Gray`
- **THEN** товар есть в результатах

#### Scenario: Empty query
- **WHEN** покупатель открывает страницу поиска с пустым запросом
- **THEN** фильтры не включаются, страница остаётся страницей темы, как раньше

### Requirement: The last word matches word beginnings
Последнее слово запроса SHALL находить слова товара, которые с него начинаются. Остальные слова запроса MUST совпадать со словом товара целиком (или с опечаткой по правилу опечаток).

#### Scenario: Unfinished last word
- **WHEN** покупатель ищет `gray nightst`
- **THEN** серые товары, в названии которых есть `Nightstand`, есть в результатах

#### Scenario: Earlier word is not a prefix
- **WHEN** покупатель ищет `red sofa`, а у товара в названии `Redwood Sofa` и нет слова `red`
- **THEN** товар не найден по слову `red`

### Requirement: Search tolerates typos in product names
Слово запроса длиной от 4 букв SHALL находить слово названия товара, отличающееся одной правкой (замена, вставка, удаление буквы). Слово от 8 букв SHALL находить слово, отличающееся двумя правками. Слова короче 4 букв MUST совпадать точно или как начало слова.

#### Scenario: One typo
- **WHEN** покупатель ищет `sofs`
- **THEN** товары с `Sofa` в названии есть в результатах

#### Scenario: Short word is not fuzzy
- **WHEN** покупатель ищет `bd`
- **THEN** товары находятся только по словам, начинающимся с `bd`, а не по `bed`

### Requirement: SKU matches only exactly or by its beginning
Слово запроса SHALL находить товар по SKU, только если SKU совпадает с ним полностью или начинается с него (без учёта регистра). Опечатки и совпадение с серединой SKU MUST NOT находить товар по SKU.

#### Scenario: SKU typed in full
- **WHEN** покупатель ищет `B123-31`, а у товара SKU `b123-31`
- **THEN** товар есть в результатах и стоит первым при сортировке «Relevance»

#### Scenario: Part from the middle of a SKU
- **WHEN** покупатель ищет `23-3`, а такие символы есть только в середине SKU товара
- **THEN** товар не найден по SKU

### Requirement: All words first, any word as a fallback
Клиент SHALL сначала отбирать товары, в которых найдены все слова запроса (с учётом начал слов, опечаток и синонимов). Если таких товаров нет, клиент SHALL показать товары, в которых найдено хотя бы одно слово.

#### Scenario: Every word found
- **WHEN** покупатель ищет `gray sofa`, и есть серые диваны
- **THEN** в результатах только товары, где есть и `gray`, и `sofa`

#### Scenario: No product has every word
- **WHEN** покупатель ищет `gray hammock`, и ни в одном товаре нет обоих слов
- **THEN** в результатах товары, где есть `gray` или `hammock`, а под заголовком результатов пометка `Showing partial matches`

### Requirement: Facet values are searchable
Значения характеристик товара из файла (то, из чего строятся фасеты: цвет, материал, размер и т. п.) SHALL участвовать в поиске так же, как бренд: без опечаток и с меньшим весом, чем название. Слова одного запроса SHALL находиться в разных полях одного товара.

#### Scenario: Words in different fields
- **WHEN** покупатель ищет `gray sofa`, у товара `Sofa` в названии, а `Gray` только в характеристике Color
- **THEN** товар есть в результатах при поиске по всем словам

### Requirement: Name and SKU weigh more than brand and category
При сортировке «Relevance» совпадение в названии или SKU SHALL поднимать товар выше, чем такое же совпадение только в бренде, категории или характеристиках. Точное совпадение слова SHALL стоять выше совпадения по началу слова или с опечаткой.

#### Scenario: Name above category
- **WHEN** покупатель ищет `sofa`, у товара A `Sofa` в названии, а у товара B это слово только в адресе категории
- **THEN** товар A стоит выше товара B

### Requirement: Relevance sort on the search page
На странице поиска список сортировок SHALL содержать «Relevance», и она SHALL быть выбрана, если в адресе страницы нет другой сортировки. Остальные сортировки и все фильтры SHALL работать на найденных товарах. На странице категории «Relevance» MUST NOT появляться.

#### Scenario: Search page opened
- **WHEN** покупатель открывает `search.php?search_query=sofa`
- **THEN** выбрана сортировка «Relevance», самые подходящие товары стоят первыми

#### Scenario: Another sort chosen
- **WHEN** покупатель выбирает «Price: Ascending» на странице поиска
- **THEN** найденные товары стоят по цене, адрес страницы хранит выбранную сортировку

#### Scenario: Category page
- **WHEN** покупатель открывает страницу категории
- **THEN** в списке сортировок нет «Relevance»

### Requirement: Merchant synonyms widen the query
Клиент SHALL читать группы синонимов из конфигурации страницы. Слово запроса из группы SHALL находить товары с любым словом этой группы, с тем же правилом опечаток. Без групп поиск SHALL работать как без синонимов.

#### Scenario: Synonym group
- **WHEN** в настройках есть группа `couch, sofa`, и покупатель ищет `couch`
- **THEN** в результатах есть товары с `Sofa` в названии

#### Scenario: Config without synonyms
- **WHEN** в конфигурации страницы нет синонимов (старый тег)
- **THEN** поиск работает, ошибок в консоли нет

### Requirement: Synonyms are edited in the app settings
Форма настроек приложения SHALL содержать поле синонимов: одна группа на строку, слова через запятую. После сохранения группы SHALL попасть в конфигурацию страницы магазина. Строки с одним словом и пустые строки MUST отбрасываться. Больше 200 групп, слово длиннее 50 символов или больше 10 000 символов всего MUST отклоняться с понятным сообщением.

#### Scenario: Merchant saves synonyms
- **WHEN** мерчант вписывает строку `couch, sofa, loveseat` и сохраняет настройки
- **THEN** на витрине поиск `couch` находит диваны без нового выпуска клиента

#### Scenario: Too many groups
- **WHEN** мерчант сохраняет 201 группу синонимов
- **THEN** настройки не сохраняются, форма объясняет, что групп не больше 200

### Requirement: Each search is reported to the store analytics
Один раз при открытии страницы поиска клиент SHALL добавить в `window.dataLayer` событие `{ event: 'search', search_term, results_count }`. `search_term` — запрос без лишних пробелов, не длиннее 100 символов, `results_count` — число найденных товаров до фильтров. Если `window.dataLayer` нет, клиент SHALL создать его массивом. Смена фильтров, сортировки и страницы MUST NOT добавлять событий.

#### Scenario: Search without results
- **WHEN** покупатель ищет `hammock`, и ничего не найдено
- **THEN** в `window.dataLayer` одно событие `search` с `search_term: 'hammock'` и `results_count: 0`

#### Scenario: Filter changed on the search page
- **WHEN** покупатель отмечает фасет на странице поиска
- **THEN** новых событий `search` в `window.dataLayer` нет

### Requirement: Search is also sent through gtag when the page has it
Если на странице есть функция `window.gtag`, клиент SHALL один раз при открытии страницы поиска также вызвать `gtag('event', 'search', { search_term, results_count })` с теми же значениями. Ошибка внутри `gtag` MUST NOT мешать странице и фильтрам.

#### Scenario: Store with GA4 through gtag.js
- **WHEN** на странице подключён gtag.js без GTM, и покупатель ищет `sofa`
- **THEN** вызван `gtag('event', 'search', ...)` с `search_term: 'sofa'` и числом найденных товаров

#### Scenario: gtag throws
- **WHEN** `window.gtag` бросает исключение
- **THEN** фильтры и результаты поиска на странице работают

### Requirement: Search index is reused within a build
Поисковый индекс SHALL строиться не чаще одного раза на сборку файлов. Повторный поиск в той же сборке SHALL обходиться без загрузки файла всех товаров и без перестройки индекса, если хранилище браузера доступно. Без хранилища поиск SHALL работать, строя индекс заново.

#### Scenario: Second search in the session
- **WHEN** покупатель делает второй поиск, а оглавление файлов называет ту же сборку
- **THEN** файл всех товаров не загружается, индекс берётся из хранилища браузера

#### Scenario: Storage unavailable
- **WHEN** IndexedDB недоступен (приватное окно)
- **THEN** результаты поиска те же, индекс строится при каждом поиске
