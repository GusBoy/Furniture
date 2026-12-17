Feature: Uninstalling the app
  BigCommerce calls the uninstall callback. The app removes its tags from the storefront and forgets the store.

  Scenario: An installed store uninstalls the app
    Given store "abc123" has installed the app
    When store "abc123" uninstalls the app
    Then the page tags are removed
    And the store "abc123" is forgotten

  Scenario: BigCommerce fails to remove the tags
    Given store "abc123" has installed the app
    And BigCommerce fails to remove the tags
    When store "abc123" uninstalls the app
    Then the store "abc123" is forgotten
