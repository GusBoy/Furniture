Feature: Signing in to an admin site
  The old admin sites let in the users listed in their Web.config, by name and password, with FormsAuthentication.
  The new sites read the same list from the prepared copy of that file, so the same people sign in with the same
  passwords. Repeated wrong passwords now lock the name out for a while, and nobody can register.

  Background:
    Given the old Web.config lists these users with clear passwords:
      | name     | password        |
      | admin    | Correct-Horse-1 |
      | Ops.Team | p@ss word       |
    And the old forms timeout is 45 minutes

  Scenario: A listed user signs in with their password
    When "admin" signs in with "Correct-Horse-1"
    Then the sign-in succeeds
    And the session lasts 45 minutes

  Scenario: The user name is not case sensitive, the password is
    When "ADMIN" signs in with "Correct-Horse-1"
    Then the sign-in succeeds
    When "admin" signs in with "correct-horse-1"
    Then the sign-in is refused with "The user name or password provided is incorrect."

  Scenario: Someone who is not listed cannot sign in
    When "guest" signs in with "Correct-Horse-1"
    Then the sign-in is refused with "The user name or password provided is incorrect."

  Scenario: Five wrong passwords lock the name for five minutes
    Given "Ops.Team" has typed a wrong password 5 times
    When "Ops.Team" signs in with "p@ss word"
    Then the sign-in is refused with "Too many failed sign-in attempts. Try again in a few minutes."
    When 5 minutes pass
    And "Ops.Team" signs in with "p@ss word"
    Then the sign-in succeeds

  Scenario: A lockout of one name does not stop another
    Given "Ops.Team" has typed a wrong password 5 times
    When "admin" signs in with "Correct-Horse-1"
    Then the sign-in succeeds

  Scenario: Hashed passwords from the old file still work
    Given the old Web.config lists these users with SHA1 passwords:
      | name | password                                 |
      | ops  | 5BAA61E4C9B93F3F0682250B6CF8331B7EE68FD8 |
    When "ops" signs in with "password"
    Then the sign-in succeeds
