import type { ReactNode } from 'react'
import {
  BookOutlined, BulbOutlined, CheckCircleOutlined, ClockCircleOutlined, CodeOutlined, CoffeeOutlined, DashboardOutlined,
  DollarOutlined, ExperimentOutlined, FireOutlined, HeartOutlined, LineChartOutlined, MobileOutlined, MoonOutlined,
  RocketOutlined, SmileOutlined, SunOutlined, ThunderboltOutlined, TrophyOutlined,
} from '@ant-design/icons'
import type { GoalKind } from '../models'

/** The icons a goal can pick (stored by key in goa001.icon). */
export const GOAL_ICONS: Record<string, ReactNode> = {
  drop: <ExperimentOutlined />,
  book: <BookOutlined />,
  run: <ThunderboltOutlined />,
  fire: <FireOutlined />,
  heart: <HeartOutlined />,
  sleep: <MoonOutlined />,
  sun: <SunOutlined />,
  coffee: <CoffeeOutlined />,
  mood: <SmileOutlined />,
  phone: <MobileOutlined />,
  code: <CodeOutlined />,
  idea: <BulbOutlined />,
  money: <DollarOutlined />,
  trophy: <TrophyOutlined />,
  rocket: <RocketOutlined />,
  scale: <DashboardOutlined />,
}

export const KIND_ICONS: Record<GoalKind, ReactNode> = {
  quantity: <ExperimentOutlined />,
  duration: <ClockCircleOutlined />,
  check: <CheckCircleOutlined />,
  value: <LineChartOutlined />,
  scale: <SmileOutlined />,
}
