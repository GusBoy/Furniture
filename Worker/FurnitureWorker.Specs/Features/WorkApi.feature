Feature: The service's API for the shipping-rate sites and the filter admin
  The shipping-rate sites ask the service for the boxes of the products in a cart. The filter admin lists a merchant's
  stores and starts a store's filter run. Every call carries the service key; the filter calls also carry the
  merchant's login. The answers are the texts and lists the callers already read.

  Background:
    Given the service key is "key-1"
    And the merchant "owner@example.com" has the stores "store1" and "store2"

  Rule: Boxes

    Scenario: A shipping-rate site gets the boxes of the products in a cart
      Given the box list has loaded with "A1" in 2 boxes and "B2" in 1 box
      When a site with the key asks for the boxes of "A1" and "Z9"
      Then it gets the boxes of "A1" only

    Scenario: A caller without the key is turned away
      Given the box list has loaded with "A1" in 2 boxes and "B2" in 1 box
      When a site with the key "wrong" asks for the boxes of "A1" and "Z9"
      Then it is told "Access denied for this domain"

    Scenario: Before the box list has loaded the site is told nothing was found
      When a site with the key asks for the boxes of "A1" and "Z9"
      Then it is told "Can not find domain"

  Rule: Filter runs

    Scenario: The merchant starts a store's filter run
      When the merchant starts the filter run of "store1"
      Then they are told "Executed"
      And the status of "store1" is "Running since" the start time
      And the status of "store2" is "Not running"

    Scenario: Starting a run that is already going does not start a second one
      Given the merchant started the filter run of "store1"
      When the merchant starts the filter run of "store1"
      Then they are told "Running since" the start time
      And the filter of "store1" was started once

    Scenario: A merchant cannot run another merchant's store
      When the merchant "someone@example.com" starts the filter run of "store1"
      Then they are told "Access denied for this domain"

    Scenario: The admin lists the merchant's stores with their status
      Given the merchant started the filter run of "store2"
      When the admin asks for the stores of "owner@example.com"
      Then the stores are:
        | store  | status        |
        | store1 | Not running   |
        | store2 | Running since |
