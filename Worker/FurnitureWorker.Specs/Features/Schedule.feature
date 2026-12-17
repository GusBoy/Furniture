Feature: When the service runs its jobs
  The service imports and exports products on a daily timetable kept in the old config file. Each job has a time of
  day; an empty time means the job does not run. An operator can also list jobs to run as soon as the service starts.

  Rule: Daily jobs

    Scenario: A job runs at its time today when that time is still ahead
      Given the clock in Chisinau shows 2026-12-17 01:00
      When the job time is "02:00"
      Then the job waits 1 hour

    Scenario: A job whose time has passed runs tomorrow
      Given the clock in Chisinau shows 2026-12-17 03:00
      When the job time is "02:00"
      Then the job waits 23 hours

    Scenario: An empty time means the job never runs
      Given the clock in Chisinau shows 2026-12-17 03:00
      When the job time is ""
      Then the job never runs

    Scenario: Clocks going forward do not make a job an hour late
      Given the clock in Chisinau shows 2027-03-27 22:00
      When the job time is "04:00"
      Then the job waits 5 hours

  Rule: Jobs run at start

    Scenario: Listed jobs run one after another, then the repeating ones go on daily
      When the service starts with "ExportRemap, FillComplexSku"
      Then these jobs run first, in this order:
        | job            |
        | ExportRemap    |
        | FillComplexSku |
      And these jobs then go on on their daily time:
        | job         |
        | ExportRemap |

    Scenario: A misspelt job name is reported and the other jobs still run
      When the service starts with "FillComplexSku,Nope"
      Then the operator is told that "Nope" is not a job
      And these jobs run first, in this order:
        | job            |
        | FillComplexSku |

    Scenario: Without a list the service waits for the times of its eight daily jobs
      When the service starts with ""
      Then no job runs first
      And these jobs then go on on their daily time:
        | job                                  |
        | AllProcess                           |
        | ApiPage                              |
        | ApiDetails                           |
        | DirectByCustomer                     |
        | DirectDetails                        |
        | ExportBigCommerce                    |
        | FillFromAPIAndSaveAllCoasterProducts |
        | StartFilter                          |
