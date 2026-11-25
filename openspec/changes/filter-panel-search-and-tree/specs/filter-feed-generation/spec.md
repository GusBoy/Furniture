# Spec Delta

## ADDED Requirements

### Requirement: A category file lists its subcategory tree
Файл категории SHALL содержать список всех её видимых подкатегорий на любой глубине. Каждая запись: id, id родителя, название, адрес страницы (если есть) и порядок в меню магазина. Список SHALL строиться по дереву категорий магазина. Его MUST NOT быть, если магазин отключил фасет Category или подкатегории в файлах категорий. У листовой категории список SHALL быть пустым.

#### Scenario: Three levels
- **WHEN** у категории Furniture есть Bedroom, у Bedroom есть Beds, у Beds есть King Beds
- **THEN** файл Furniture перечисляет Bedroom (родитель Furniture), Beds (родитель Bedroom) и King Beds (родитель Beds) с их порядком в меню

#### Scenario: Subcategories switched off
- **WHEN** у магазина включена настройка не загружать товары подкатегорий
- **THEN** в файлах категорий нет списка подкатегорий

#### Scenario: Hidden subcategory
- **WHEN** подкатегория скрыта в магазине
- **THEN** её нет в списке, и она не становится родителем других записей

### Requirement: Products carry their categories within the file
Каждый товар в файле категории SHALL нести список id своих категорий, входящих в этот файл: сама категория и её подкатегории. Категории товара вне этой ветки MUST NOT попадать в список.

#### Scenario: Product in two subcategories
- **WHEN** товар лежит в Bedroom и Chairs, обе внутри Furniture
- **THEN** в файле Furniture у товара оба id, а в файле Bedroom только id Bedroom

#### Scenario: Product in another branch too
- **WHEN** товар лежит в King Beds и в категории Sale вне Furniture
- **THEN** в файле Furniture у товара только id King Beds

### Requirement: Tree data does not break existing clients
Новые данные дерева SHALL только добавляться к файлу категории. Номер формата и подпись файлов MUST NOT меняться. Поле товара `Category`, по которому клиенты 1.6 и 1.7 строят плоский фасет, SHALL сохраняться с прежними значениями.

#### Scenario: Old client reads a new file
- **WHEN** магазин работает на клиенте 1.7.0, а генератор уже пишет дерево
- **THEN** страница категории показывает тот же плоский фасет Category и те же товары, что до перегенерации
