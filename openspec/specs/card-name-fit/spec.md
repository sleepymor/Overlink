# Card Name Fit Specification

## Purpose

Derived from the code on 2026-12-05. Subordinate to code: where this disagrees with the implementation, the implementation is correct and this file is stale.

## Requirements

### Requirement: Card name fitting
The system SHALL A card name fits its plate in one of three ways: one line at full scale, one line shrunk to a minimum of 0.6 scale, or two lines stacked at full scale. The decision is based on one-line width, two-line width (split at the space), and plate width. If the name fits one line, it is not shrunk or stacked. If one-line scale falls below 0.6, two-line stacking is tried; if that also fails, the name renders at minimum scale and does not fit.

#### Scenario: One line fits
- **WHEN** one-line width is within the plate width
- **THEN** the name renders full scale on one line and fits

#### Scenario: Shrink to minimum
- **WHEN** one-line scale is below 0.6 and two lines fit
- **THEN** the name stacks on two lines at full scale

#### Scenario: Name does not fit
- **WHEN** neither one line at minimum scale nor two lines fit
- **THEN** the name renders at 0.6 scale stacked and does not fit


