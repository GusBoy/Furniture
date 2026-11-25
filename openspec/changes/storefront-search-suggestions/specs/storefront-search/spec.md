# Spec Delta

## ADDED Requirements

### Requirement: An empty search is retried with corrected words
Если по фразе не нашёлся ни один товар (ни со всеми словами, ни с любым словом), поиск SHALL заменить каждое слово, которого нет в словаре каталога, на ближайшее слово словаря и повторить поиск. Ближайшее слово SHALL отличаться не больше чем на 2 правки для слов до 7 букв и не больше чем на 3 для более длинных; при равенстве выбирается более частое в каталоге. Если исправленная фраза совпадает с исходной или тоже ничего не находит, результат SHALL оставаться пустым.

#### Scenario: Two typos in a short word
- **WHEN** покупатель ищет `drser`, и ни один товар не найден
- **THEN** поиск повторяется по `dresser`, и показываются комоды

#### Scenario: Nothing close
- **WHEN** покупатель ищет `zzqx`
- **THEN** результат пустой, как раньше

#### Scenario: One word fine, one misspelt
- **WHEN** покупатель ищет `gray reclnr`, и ничего не найдено
- **THEN** поиск повторяется по `gray recliner`

### Requirement: The corrected search is shown as such
Когда показаны товары по исправленной фразе, под заголовком страницы поиска SHALL быть строка «No results for '<исходная>'. Showing results for '<исправленная>'», а заголовок SHALL называть число найденных по исправленной фразе. Событие поиска для аналитики SHALL отправляться с исходной фразой и числом 0, а исправленная фраза SHALL передаваться отдельным полем `corrected_term`.

#### Scenario: Heading
- **WHEN** покупатель ищет `drser`, и найдено 3 комода по `dresser`
- **THEN** заголовок «3 results for 'dresser'», под ним «No results for 'drser'. Showing results for 'dresser'»

#### Scenario: Analytics
- **WHEN** показаны результаты по исправленной фразе
- **THEN** в `dataLayer` одно событие `search` с `search_term: 'drser'`, `results_count: 0`, `corrected_term: 'dresser'`
