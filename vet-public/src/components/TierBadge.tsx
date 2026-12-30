import { addonFromPrice, money, type Pricing } from '@/lib/plans'
import type { FeatureItem } from '@/lib/features'

export default function TierBadge({ feature, pricing }: { feature: FeatureItem; pricing: Pricing }) {
  if (!feature.addonCode) {
    return (
      <span className="rounded-full bg-success-soft px-2.5 py-0.5 text-xs font-medium text-success-strong">
        Incluido en el plan base
      </span>
    )
  }

  const addon = pricing.addons.find((a) => a.code === feature.addonCode)
  const priceLabel = addon ? ` · +${money(addonFromPrice(addon), pricing.plan.currency)}/mes` : ''

  return (
    <span className="rounded-full bg-info-soft px-2.5 py-0.5 text-xs font-medium text-info-strong">
      Módulo extra{priceLabel}
    </span>
  )
}
