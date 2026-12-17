Feature: Filter settings
  The merchant opens the app inside the BigCommerce control panel, chooses which facets and ranges the storefront
  filter shows, the default sorting and search synonyms, and saves. The storefront config is republished on save.

  Background:
    Given store "abc123" has installed the app
    And its settings list the facets "Color, Size" with "Color" ticked

  Scenario: The merchant opens the settings
    When the merchant opens the app
    Then the settings form is shown
    And the facets "Color, Size" are listed

  Scenario: The settings file is not there yet
    Given the store has no settings file
    When the merchant opens the app
    Then the page says the filter settings are not ready yet

  Scenario: The merchant changes the filters and saves
    When the merchant switches the filters on, ticks only "Size", sorts by "price_asc" and saves
    Then the settings are saved
    And only the facet "Size" is ticked
    And the storefront config is republished without creating new tags

  Scenario: Search synonyms over the limit are refused
    When the merchant enters 201 synonym groups and saves
    Then the settings are not saved
    And the merchant is told the synonyms allow at most 200 groups
    And the form keeps what the merchant typed

  Scenario: A store that is not installed opens the app
    Given store "abc123" has uninstalled the app
    When the merchant opens the app
    Then the page says the app is not installed on this store
