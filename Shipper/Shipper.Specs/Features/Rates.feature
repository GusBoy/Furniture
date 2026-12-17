Feature: Shipping rates at checkout
  BigCommerce asks the app for rates when a shopper reaches checkout. The app turns the cart into a freight shipment,
  asks FreightClub for quotes and gives back the ones the site offers. The furniture site ships boxes from its catalog
  and offers one quote per service level; the boats site ships the products the merchant listed as pallets and offers
  the cheapest carriers.

  Rule: Furniture

    Scenario: The shopper gets the cheapest quote for each service level
      Given the furniture site
      And product "A1" ships in one box of 10 x 20 x 30 inches, 40 lb, priced 100 and needs assembly
      And FreightClub quotes:
        | carrier | service level | cost |
        | AAAA    | Threshold     | 150  |
        | BBBB    | Threshold     | 120  |
        | CCCC    | WhiteGlove    | 300  |
      When a shopper in "10001" asks for rates for 1 of "A1"
      Then the shopper sees these quotes:
        | carrier | name                  | cost |
        | CCCC    | White glove delivery  | 300  |
        | BBBB    | Threshold service     | 120  |
      And the shopper is told that delivery time starts when the goods are shipped

    Scenario: Furniture that needs no assembly gets no white glove quote
      Given the furniture site
      And product "A1" ships in one box of 10 x 20 x 30 inches, 40 lb, priced 100 and needs no assembly
      And FreightClub quotes:
        | carrier | service level | cost |
        | AAAA    | Threshold     | 150  |
        | CCCC    | WhiteGlove    | 300  |
      When a shopper in "10001" asks for rates for 1 of "A1"
      Then the shopper sees these quotes:
        | carrier | name              | cost |
        | AAAA    | Threshold service | 150  |

    Scenario: A shopper in the local area gets local delivery without asking FreightClub
      Given the furniture site
      And zip "20001" is in the local delivery area
      When a shopper in "20001" asks for rates for 5 of "A1"
      Then the shopper sees these quotes:
        | carrier | name          | cost |
        | own     | Local(20 mil) | 149  |
      And FreightClub was not asked

    Scenario: A product without sizes is reported and left out
      Given the furniture site
      And product "A1" ships in one box of 0 x 20 x 30 inches, 40 lb, priced 100 and needs assembly
      And product "B2" ships in one box of 10 x 20 x 30 inches, 40 lb, priced 50 and needs assembly
      And FreightClub quotes:
        | carrier | service level | cost |
        | AAAA    | Threshold     | 150  |
      When a shopper in "10001" asks for rates for 1 of "A1" and 1 of "B2"
      Then the shopper is told "There isn't dimensions of the product A1. Can't calculate delivery"
      And FreightClub was asked to ship only "B2[1]"

  Rule: Boats

    Scenario: The shopper gets the cheapest carriers with the markup, rounded
      Given the boats site
      And the merchant listed product "BOAT-1"
      And FreightClub quotes:
        | carrier | service level    | cost  |
        | AAAA    | CurbsideLiftGate | 500.4 |
        | BADX    | CurbsideLiftGate | 10    |
        | BBBB    | Curbside         | 300   |
        | CCCC    | CurbsideLiftGate | 400   |
        | DDDD    | CurbsideLiftGate | 200   |
      When a shopper in "10001" asks for rates for 1 of "BOAT-1"
      Then the shopper sees these quotes:
        | carrier | name                                 | cost |
        | BBBB    | Carrier Inc - Curbside service        | 330  |
        | CCCC    | Carrier Inc - CurbsideLiftGate service | 440  |
        | AAAA    | Carrier Inc - CurbsideLiftGate service | 550  |

    Scenario: A boat the merchant did not list gets no rates
      Given the boats site
      And the merchant listed product "BOAT-1"
      When a shopper in "10001" asks for rates for 1 of "BOAT-9"
      Then the shopper gets no rates
      And FreightClub was not asked

  Rule: Both sites

    Scenario Outline: FreightClub refuses the shipment
      Given the <site> site
      And product "A1" ships in one box of 10 x 20 x 30 inches, 40 lb, priced 100 and needs assembly
      And the merchant listed product "A1"
      And FreightClub refuses with "Error Code 12: bad zip"
      When a shopper in "10001" asks for rates for 1 of "A1"
      Then the shopper is told to contact the store with the ID of the error
      And the shopper sees no quotes

      Examples:
        | site      |
        | furniture |
        | boats     |
