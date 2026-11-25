# Spec Delta

## ADDED Requirements

### Requirement: The feed index names its categories
Каждая запись категории в оглавлении файлов (`feeds/index.json`) SHALL содержать название категории (`name`) рядом с адресом, именем файла и числом товаров. Поле SHALL только добавляться. Номер формата и подпись файлов MUST NOT меняться, а клиенты, которые поле не читают, MUST работать как раньше.

#### Scenario: Index entry
- **WHEN** генератор выкладывает файлы orange5
- **THEN** запись `/living-room/accent-chairs` в `feeds/index.json` содержит `"name": "Accent Chairs"`

#### Scenario: Old client
- **WHEN** магазин работает на клиенте 1.8.0, а оглавление уже с названиями
- **THEN** страницы категорий и поиска работают как до перегенерации
