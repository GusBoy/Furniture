# Spec Delta

## ADDED Requirements

### Requirement: Every text facet has a value search
Каждый фасет, значения которого выводятся текстом (строки с чекбоксами или кнопки размеров), SHALL иметь над значениями поле «Refine Search...» при любом числе значений. Фасет, все значения которого выводятся цветовыми кружками, MUST NOT иметь такого поля. Текст в поле SHALL скрывать значения, в названии которых его нет (без учёта регистра), и MUST NOT менять выбор и список товаров.

#### Scenario: Short facet gets a search
- **WHEN** у фасета Brand три значения
- **THEN** над ними есть поле «Refine Search...», и ввод `ash` оставляет в списке только значения с `ash` в названии

#### Scenario: Size buttons get a search
- **WHEN** фасет Size показан кнопками Twin, Full, Queen, King и покупатель вводит `qu`
- **THEN** остаётся кнопка Queen, выбранные размеры и товары на странице не меняются

#### Scenario: Color swatches get no search
- **WHEN** все значения фасета Color показаны цветовыми кружками
- **THEN** у фасета нет поля «Refine Search...»

#### Scenario: Text stays after a selection
- **WHEN** в поле поиска фасета введён текст и покупатель отмечает значение
- **THEN** после перерисовки панели текст в поле, фокус и фильтрация списка сохраняются

### Requirement: Hiding the subcategory tiles never hides the products
Пока выбран фильтр, клиент SHALL прятать только плитки подкатегорий темы. Если тема положила плитки и товары в один блок `.subcategory-grid`, SHALL прятаться только список плиток внутри него, а сетка товаров, полоса действий и страницы MUST оставаться видимыми. Блок без товаров SHALL прятаться целиком, как раньше.

#### Scenario: Parent category with tiles
- **WHEN** покупатель открывает `/living-room?Category=Cocktail+Tables`, где тема положила плитки подкатегорий и сетку товаров в один блок
- **THEN** плиток не видно, а 12 карточек первой страницы видны на экране

#### Scenario: Filter cleared
- **WHEN** покупатель снимает последний фильтр
- **THEN** плитки снова видны над товарами

### Requirement: Long value lists scroll in place
Если у фасета больше десяти значений, панель SHALL показывать их прокручиваемым списком ограниченной высоты в самой панели; окно «Show More» MUST NOT открываться для таких фасетов. Короткий список MUST показываться целиком, без прокрутки.

#### Scenario: Long list
- **WHEN** у фасета Brand 40 значений
- **THEN** значения показаны в панели прокручиваемым списком, окно «Show More» не открывается

#### Scenario: Short list
- **WHEN** у фасета Brand пять значений
- **THEN** все пять видны без прокрутки

### Requirement: Category is shown as a tree when the file describes subcategories
Если файл категории содержит список её подкатегорий, фасет Category SHALL показываться деревом. Корни дерева — прямые подкатегории текущей категории, дети вложены под родителя. Порядок внутри уровня как в меню магазина, при равенстве по названию. Если списка нет или он пуст, фасет Category SHALL показываться плоским списком, как раньше.

#### Scenario: Three levels
- **WHEN** у категории Furniture есть Bedroom, у Bedroom есть Beds, у Beds есть King Beds и Queen Beds
- **THEN** в фасете Category узел Bedroom, под ним Beds, под ним King Beds и Queen Beds

#### Scenario: Old file
- **WHEN** файл категории сделан генератором без списка подкатегорий
- **THEN** фасет Category показан плоским списком значений

### Requirement: Products of the category itself have their own node
Если в файле есть товары, лежащие прямо в текущей категории, дерево SHALL иметь последним корнем узел с названием этой категории. Выбор этого узла SHALL оставлять товары, лежащие прямо в ней. Узел ведёт себя как лист: у него нет детей, а выбор всех остальных корней MUST NOT переходить на него. Если таких товаров нет, узла MUST NOT быть.

#### Scenario: Products directly in Living Room
- **WHEN** в Living Room 829 товаров и 203 из них лежат прямо в Living Room, а не в подкатегориях
- **THEN** последний корень дерева — «Living Room» со счётчиком 203, и его выбор показывает эти 203 товара

#### Scenario: No such products
- **WHEN** все товары категории лежат в её подкатегориях
- **THEN** узла с названием категории в дереве нет

### Requirement: A tree node counts and filters its whole branch
Выбранный узел SHALL пропускать товары этого узла и всех его потомков. Несколько выбранных узлов SHALL объединяться через «или», а с другими фасетами через «и». Счётчик узла SHALL равняться числу товаров ветки, прошедших остальные фильтры. Товар из двух веток SHALL считаться в обеих. Узел с нулевым счётчиком SHALL скрываться, если он не выбран и не содержит выбранных.

#### Scenario: Parent counts its branch
- **WHEN** в King Beds 3 товара, в Queen Beds 5, прямо в Beds 3
- **THEN** у Beds счётчик 11, и выбор Beds показывает эти 11 товаров

#### Scenario: Product in two branches
- **WHEN** товар лежит в Bedroom и в Chairs
- **THEN** он входит в счётчики обеих веток и показывается при выборе любой из них

### Requirement: Tree selection has three states
Чекбокс узла SHALL быть отмечен, если выбран сам узел или его предок, и показывать прочерк, если выбран кто-то из его потомков. Отметка узла SHALL снимать выбор его потомков. Если отмечены все дети родителя, выбор SHALL переходить на родителя, и так вверх по дереву. Снятие узла, отмеченного через предка, SHALL снимать предка и отмечать остальных его потомков на пути к этому узлу.

#### Scenario: Check a parent
- **WHEN** покупатель отмечает Beds
- **THEN** Beds, King Beds и Queen Beds отмечены, у Bedroom прочерк

#### Scenario: Uncheck one child under a checked parent
- **WHEN** отмечен Beds и покупатель снимает King Beds
- **THEN** отмечен только Queen Beds, у Beds и Bedroom прочерк

#### Scenario: All children checked
- **WHEN** отмечен Queen Beds и покупатель отмечает King Beds
- **THEN** выбор переходит на Beds

### Requirement: Tree branches expand and collapse
У узла с детьми SHALL быть кнопка раскрытия «+» / «−». По умолчанию SHALL быть виден первый уровень. Ветка с выбранным потомком SHALL раскрываться сама. Если корень один, он SHALL быть раскрыт. Раскрытие MUST NOT менять выбор и товары.

#### Scenario: Default view
- **WHEN** покупатель открывает категорию без выбранных фильтров
- **THEN** видны узлы первого уровня, их дети свёрнуты

#### Scenario: Selected child opens its branch
- **WHEN** покупатель открывает адрес, где выбран Queen Beds
- **THEN** ветки Bedroom и Beds раскрыты, Queen Beds отмечен

### Requirement: Tree search keeps the path to a match
Поле «Refine Search...» фасета Category в виде дерева SHALL показывать узлы, в названии которых есть текст, вместе с их предками, раскрытыми. Узлы без совпадения в себе и потомках SHALL скрываться. Если совпадений нет, SHALL показываться «No matches».

#### Scenario: Search a deep node
- **WHEN** покупатель вводит `que` в поле дерева
- **THEN** видны Bedroom, Beds и Queen Beds, остальные узлы скрыты

### Requirement: Tree selection is kept in the address by name
Выбранный узел SHALL записываться в адрес как `Category=<название>`. Если в дереве два узла с одним названием, для них SHALL записываться адрес категории, а без адреса — `id:<номер категории>`. Открытие адреса со значением `Category`, равным названию, адресу или `id:` узла, SHALL выбирать этот узел. Названию нескольких узлов соответствуют все они, поэтому старые ссылки на плоский список продолжают работать. Чип узла SHALL показывать его название, нажатие на чип SHALL снимать этот узел.

#### Scenario: Old link
- **WHEN** покупатель открывает сохранённую ссылку `/furniture/?Category=Queen%20Beds`, сделанную на плоском списке
- **THEN** в дереве отмечен Queen Beds

#### Scenario: Two nodes with one name
- **WHEN** в дереве есть Bedroom/Accessories и Dining/Accessories и покупатель отмечает первый
- **THEN** в адрес записан адрес категории `/furniture/bedroom/accessories/`, а не название

#### Scenario: Old link to a name used twice
- **WHEN** покупатель открывает старую ссылку `/living-room?Category=Motion`, а в дереве узел Motion есть под Sofas и под Loveseats
- **THEN** отмечены оба узла Motion, как раньше одно значение плоского списка

#### Scenario: Name used twice, no page
- **WHEN** два узла называются Chaises, у отмеченного нет адреса страницы, его номер 6197
- **THEN** в адрес записано `Category=id:6197`

## REMOVED Requirements

### Requirement: Long value lists are searchable and scroll in place
**Reason**: Поиск по значениям теперь есть у каждого текстового фасета, а не только у длинных. Требование разделено на «Every text facet has a value search» и «Long value lists scroll in place».
**Migration**: Поведение длинных списков не меняется: поле поиска и прокрутка остаются. Дополнительно поле появляется у коротких текстовых фасетов.
