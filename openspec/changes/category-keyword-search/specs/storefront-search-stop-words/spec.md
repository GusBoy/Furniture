# Spec Delta

## Purpose

Служебные слова запроса («for», «and», «the»…) не должны мешать поиску: они не участвуют в отборе товаров ни на странице поиска, ни в поиске по категории. Так запрос `chair for bedroom` не уходит в частичные совпадения.

## ADDED Requirements

### Requirement: Stop words do not take part in matching
Клиент SHALL убирать из запроса слова встроенного списка стоп-слов до отбора товаров: на странице поиска и в поиске по категории. Список SHALL содержать как минимум `a`, `an`, `and`, `the`, `for`, `with`, `of`, `in`, `on`, `to`, `by`, `or`, `&`. Сравнение со списком SHALL идти без учёта регистра. Стоп-слово MUST NOT делать результат частичным.

#### Scenario: Service word in the middle
- **WHEN** покупатель ищет `chair for bedroom`, и в каталоге есть стулья для спальни
- **THEN** результаты те же, что для `chair bedroom`, без пометки `Showing partial matches`

#### Scenario: Article at the start
- **WHEN** покупатель ищет `The Sofa`
- **THEN** результаты те же, что для `sofa`

#### Scenario: Category search
- **WHEN** в поле поиска по категории покупатель вводит `bed with storage`
- **THEN** в сетке те же товары, что для `bed storage`

### Requirement: A query of only stop words is kept
Если после удаления стоп-слов в запросе не осталось слов, клиент SHALL искать по исходным словам, как если бы списка не было. Запрос MUST NOT превращаться в пустой и показывать весь каталог.

#### Scenario: Only stop words
- **WHEN** покупатель ищет `the`
- **THEN** поиск идёт по слову `the` по обычным правилам, а не возвращает все товары

### Requirement: The last word is still a word beginning
Если последнее слово запроса стоп-слово, его SHALL убирать так же, как остальные. Начало слова SHALL тогда применяться к последнему оставшемуся слову. Слово, которое лишь начинается со стоп-слова (`ford`, `andes`, `theater`), MUST NOT считаться стоп-словом.

#### Scenario: Unfinished word that looks like a stop word
- **WHEN** покупатель печатает `home theat`
- **THEN** `theat` ищется как начало слова, и находятся товары `Home Theater`

#### Scenario: Stop word at the end
- **WHEN** покупатель ищет `sofa and`
- **THEN** результаты те же, что для `sofa`, начало слова применяется к `sofa`
