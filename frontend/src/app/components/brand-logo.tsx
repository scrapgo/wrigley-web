import { cn } from "../lib/utils"

interface BrandLogoProps {
    /** Show the SCRAPGO wordmark next to the mark. */
    withWordmark?: boolean
    /** Render the wordmark in light text on dark backgrounds. */
    inverted?: boolean
    /** Show the "DOWNSTREAM" product tagline beneath the wordmark. */
    withTagline?: boolean
    className?: string
    /** Height of the mark in pixels. */
    size?: number
}

export function BrandLogo({
    withWordmark = true,
    inverted = false,
    withTagline = false,
    className,
    size = 36,
}: BrandLogoProps) {
    return (
        <span className={cn("inline-flex items-center gap-2.5", className)}>
            <BrandMark size={size} />
            {withWordmark && (
                <span className="flex flex-col leading-none">
                    <span
                        className={cn(
                            "font-display text-[1.35rem] leading-none tracking-tight",
                            inverted ? "text-white" : "text-ink-900"
                        )}
                    >
                        <span className="font-light">SCRAP</span>
                        <span className="font-extrabold">GO</span>
                    </span>
                    {withTagline && (
                        <span
                            className={cn(
                                "mt-1 text-[0.5625rem] font-semibold uppercase tracking-[0.28em]",
                                inverted ? "text-brand-400" : "text-brand-600"
                            )}
                        >
                            Downstream
                        </span>
                    )}
                </span>
            )}
        </span>
    )
}

export function BrandMark({ size = 36, className }: { size?: number; className?: string }) {
    return (
        <img
            src="/scrapgo-mark-transparent.png"
            alt="ScrapGo"
            className={cn("shrink-0 object-contain", className)}
            width={size * (92 / 102)}
            height={size}
        />
    )
}
