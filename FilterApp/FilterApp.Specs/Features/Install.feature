Feature: Installing the app
  A merchant installs Orange Filters from the BigCommerce marketplace. BigCommerce calls the auth callback with a code;
  the app gets a store token, remembers the store, gives it default settings and puts the filter on the storefront.

  Background:
    Given BigCommerce accepts the install code

  Scenario: A new store installs the app
    When store "abc123" installs the app
    Then the install succeeds
    And the store "abc123" is remembered with the new token
    And the store has default settings with the filters switched off
    And the storefront token is issued and the page tags are created
    And the team gets one "app installed" notification

  Scenario: Reinstalling keeps the merchant's settings
    Given store "abc123" has the filters switched on
    When store "abc123" installs the app
    Then the filters of store "abc123" are still switched on

  Scenario: BigCommerce calls the callback twice for one install
    When store "abc123" installs the app
    And store "abc123" installs the app with the same code again
    Then the team gets one "app installed" notification

  Scenario: The app was approved without the storefront permission
    Given the store did not grant the storefront token permission
    When store "abc123" installs the app
    Then the install succeeds
    And the merchant is told to reinstall and approve the permissions

  Scenario: BigCommerce refuses the install code
    Given BigCommerce refuses the install code
    When store "abc123" installs the app
    Then the install fails with a message to try again
    And nothing is saved for store "abc123"
