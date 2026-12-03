import type { ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Form, InputNumber, Radio, Select, Space, Switch, Typography, theme } from 'antd'
import dayjs from 'dayjs'
import { RATE_KINDS, SOLVE_FOR, TAX_KINDS, type Scenario } from '../../lib/calculator'
import { formatMoney } from '../../lib/format'

function FormGroup({ title, children }: { title: string; children: ReactNode }) {
  const { token } = theme.useToken()
  return (
    <section className="mb-2">
      <div
        className="mb-3 pb-1 text-xs font-semibold uppercase tracking-wider"
        style={{ color: token.colorTextSecondary, borderBottom: `1px solid ${token.colorBorderSecondary}` }}
      >
        {title}
      </div>
      <div className="grid grid-cols-1 gap-x-4 sm:grid-cols-2">{children}</div>
    </section>
  )
}

const money = { style: { width: '100%' }, min: 0, step: 100, prefix: 'R$' }
const percent = { style: { width: '100%' }, step: 0.1, suffix: '%' }

/** One scenario's fields; the one being solved for leaves the form (CA-8). Remount it (key) to load new values. */
export function ScenarioForm({ value, onChange }: { value: Scenario; onChange: (changed: Partial<Scenario>) => void }) {
  const { t } = useTranslation()
  const solving = value.solveFor
  const show = (field: Scenario['solveFor']) => solving !== field

  return (
    <Form layout="vertical" initialValues={value} onValuesChange={(changed) => onChange(changed)} requiredMark={false}>
      <Form.Item name="solveFor" label={t('finances.calculator.solveFor')}>
        <Radio.Group
          optionType="button"
          buttonStyle="solid"
          className="flex flex-wrap gap-y-2"
          options={SOLVE_FOR.map((v) => ({ value: v, label: t(`finances.calculator.solve.${v}`) }))}
        />
      </Form.Item>

      <FormGroup title={t('finances.calculator.groupMoney')}>
        {show('initial') && (
          <Form.Item
            name="initial"
            label={t('finances.calculator.initial')}
            extra={value.initialCost !== undefined &&
              t('finances.calculator.fromApplication', { cost: formatMoney(value.initialCost, 'BRL'), months: value.initialAgeMonths ?? 0 })}
          >
            <InputNumber {...money} />
          </Form.Item>
        )}
        {show('contribution') && (
          <Form.Item name="contribution" label={t('finances.calculator.contribution')}>
            <InputNumber {...money} />
          </Form.Item>
        )}
        <Form.Item name="contributionAt" label={t('finances.calculator.contributionAt')}>
          <Radio.Group
            options={[
              { value: 'start', label: t('finances.calculator.atStart') },
              { value: 'end', label: t('finances.calculator.atEnd') },
            ]}
          />
        </Form.Item>
        <Form.Item name="raise" label={t('finances.calculator.raise')}>
          <InputNumber {...percent} min={0} />
        </Form.Item>
        <Form.Item name="extraMonth" label={t('finances.calculator.extraMonth')}>
          <Select
            allowClear
            placeholder={t('finances.calculator.noExtra')}
            options={Array.from({ length: 12 }, (_, i) => ({ value: i + 1, label: dayjs().month(i).format('MMMM') }))}
          />
        </Form.Item>
        {value.extraMonth != null && (
          <Form.Item name="extraAmount" label={t('finances.calculator.extraAmount')}>
            <InputNumber {...money} />
          </Form.Item>
        )}
      </FormGroup>

      <FormGroup title={t('finances.calculator.groupRate')}>
        <Form.Item name="rateKind" label={t('finances.calculator.rateKind')}>
          <Select options={RATE_KINDS.map((v) => ({ value: v, label: t(`finances.calculator.rateKinds.${v}`) }))} />
        </Form.Item>
        {show('rate') && (
          <Form.Item label={t(`finances.calculator.rateLabel.${value.rateKind}`)}>
            <Space.Compact className="w-full">
              <Form.Item name="rate" noStyle>
                <InputNumber {...percent} aria-label={t(`finances.calculator.rateLabel.${value.rateKind}`)} />
              </Form.Item>
              {value.rateKind === 'pre' && (
                <Form.Item name="ratePeriod" noStyle>
                  <Select
                    style={{ width: 110 }}
                    options={[
                      { value: 'year', label: t('finances.calculator.perYear') },
                      { value: 'month', label: t('finances.calculator.perMonth') },
                    ]}
                  />
                </Form.Item>
              )}
            </Space.Compact>
          </Form.Item>
        )}
        {(value.rateKind === 'cdi' || value.rateKind === 'cdi-plus') && (
          <Form.Item name="cdi" label={t('finances.calculator.cdi')}>
            <InputNumber {...percent} />
          </Form.Item>
        )}
        {value.rateKind === 'selic-plus' && (
          <Form.Item name="selic" label={t('finances.calculator.selic')}>
            <InputNumber {...percent} />
          </Form.Item>
        )}
        <Form.Item name="ipca" label={t('finances.calculator.ipca')} extra={t('finances.calculator.ipcaHelp')}>
          <InputNumber {...percent} />
        </Form.Item>
        <Form.Item name="tax" label={t('finances.calculator.tax')} className="sm:col-span-2">
          <Radio.Group options={TAX_KINDS.map((v) => ({ value: v, label: t(`finances.calculator.taxKinds.${v}`) }))} />
        </Form.Item>
      </FormGroup>

      <FormGroup title={t('finances.calculator.groupTerm')}>
        {show('months') && (
          <Form.Item label={t('finances.calculator.term')}>
            <Space.Compact className="w-full">
              <Form.Item name="term" noStyle>
                <InputNumber style={{ width: '100%' }} min={0} max={value.termUnit === 'years' ? 100 : 1200} aria-label={t('finances.calculator.term')} />
              </Form.Item>
              <Form.Item name="termUnit" noStyle>
                <Select
                  style={{ width: 110 }}
                  options={[
                    { value: 'years', label: t('finances.calculator.years') },
                    { value: 'months', label: t('finances.calculator.months') },
                  ]}
                />
              </Form.Item>
            </Space.Compact>
          </Form.Item>
        )}
        <Form.Item
          name="goal"
          label={t('finances.calculator.goal')}
          extra={solving === 'final' ? t('finances.calculator.goalOptional') : undefined}
        >
          <InputNumber {...money} />
        </Form.Item>
        <Form.Item name="goalReal" label={t('finances.calculator.goalReal')} valuePropName="checked">
          <Switch />
        </Form.Item>
        <Form.Item name="withdrawal" label={t('finances.calculator.withdrawal')} extra={t('finances.calculator.withdrawalHelp')}>
          <InputNumber {...money} />
        </Form.Item>
      </FormGroup>
      <Typography.Text type="secondary" className="text-xs">
        {t('finances.calculator.leftOut')}
      </Typography.Text>
    </Form>
  )
}
