
# Relativistic Effects in Unity

## Module layout

- Graphics
- Physics
  - CentralBody
    - > Has mass that dominates a relativistic system. Has mass, spin, and charge?
  - RelativisticBody
    - > Bodies that are tracked by the relativistic system. They have 4 momentum, 4 position, and a trajectory history.
    - MassiveBody
      - > Bodies with significant mass.
    - ControlledBody
      - > Body that does not have significant mass but is influenced by the central body and massive bodies, and other non-conservative forces. Also couples to a Massive body that is within some distance, allowing for a transition from relativity-driven physics to unity physics.
  - Integrators
  - System
  - Time warp
  - Trajectory recording
