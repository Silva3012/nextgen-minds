export const PIN_LENGTH = 4;

/** Adds a digit to the PIN. Ignores anything that is not one digit, and stops at four. */
export function addDigit(pin: string, key: string): string {
    if (!/^\d$/.test(key) || pin.length >= PIN_LENGTH) return pin;
    return pin + key;
}

/** Removes the last digit. */
export function deleteDigit(pin: string): string {
    return pin.slice(0, -1);
}

export function isPinComplete(pin: string): boolean {
    return pin.length === PIN_LENGTH;
}

export function pinDotsLabel(pin: string): string {
    return `${pin.length} of ${PIN_LENGTH} digits entered`;
}
