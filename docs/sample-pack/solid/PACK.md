---
name: SOLID Principles
description: Problems based on the five SOLID principles of object-oriented design.
---
Create problems that fix the pain caused by violating the SOLID principles in Unity game client code.

- Don't ask the learner to name the principle. Instead, make the pain of the violation visible in the code (one change spreads to many places, adding a feature means editing existing code, the code is hard to test).
- Make the problems solvable with tools common in Unity, such as MonoBehaviour, ScriptableObject, C# events, and interfaces.
- Deduct points for answers that over-apply the principles and just multiply tiny classes and interfaces.

## Single Responsibility Principle (SRP)
A class should have only one reason to change.
Example: one PlayerController handles input, movement, health, UI updates, and saving, so changing any of them means touching the same file.

## Open-Closed Principle (OCP)
You should be able to add new features without modifying existing code.
Example: code that needs another case in a switch statement every time a new weapon or skill type is added.

## Liskov Substitution Principle (LSP)
A subclass must not break the promised behavior when used in place of its base class.
Example: an InvincibleEnemy derived from Enemy throws an exception or does nothing in TakeDamage, so callers have to check the type.

## Interface Segregation Principle (ISP)
Don't force code to depend on methods it doesn't use.
Example: chests, doors, and NPCs all implement one giant IInteractable and end up full of empty methods.

## Dependency Inversion Principle (DIP)
High-level logic should depend on abstractions (interfaces), not on concrete classes.
Example: game logic grabs a specific save, sound, or ad implementation directly via FindObjectOfType or new, making it hard to swap or test.
