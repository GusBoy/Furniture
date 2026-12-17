Feature: Listing the boats to ship
  On the boats site the merchant types the SKUs of the products the app should ship. The app looks them up in the
  store and keeps their sizes, weight and price; only these products get rates.

  Background:
    Given store "abc123" has installed the app

  Scenario: The merchant lists products, one of them unknown
    Given the store sells "BOAT-1" and "BOAT-2"
    When the merchant lists "BOAT-1, BOAT-2\nBOAT-9"
    Then the app ships "BOAT-1" and "BOAT-2" for store "abc123"
    And the merchant is told that "BOAT-9" was not found

  Scenario: Listing again replaces the list
    Given the store sells "BOAT-1" and "BOAT-2"
    And the merchant listed "BOAT-1, BOAT-2"
    When the merchant lists "BOAT-2"
    Then the app ships only "BOAT-2" for store "abc123"

  Scenario: An empty list changes nothing
    Given the store sells "BOAT-1" and "BOAT-2"
    And the merchant listed "BOAT-1"
    When the merchant lists " , "
    Then the merchant is told "Can't find the SKUs"
    And the app ships only "BOAT-1" for store "abc123"
