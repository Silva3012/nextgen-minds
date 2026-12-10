import { PIN_LENGTH, pinDotsLabel } from "../pinPad";

type PinDotsProps = { pin: string };

const slots = Array.from({ length: PIN_LENGTH }, (_, slot) => slot);

export function PinDots({ pin }: PinDotsProps) {
    return (
        <div className="flex gap-4">
            <div aria-hidden="true" className="flex gap-4">
                {slots.map((slot) => (
                    <span
                        key={slot}
                        className={`size-[18px] rounded-full ${slot < pin.length ? "bg-accent" : "border-2 border-input-border"}`}
                    />
                ))}
            </div>
            <span role="status" aria-live="polite" className="sr-only">
                {pinDotsLabel(pin)}
            </span>
        </div>
    );
}
