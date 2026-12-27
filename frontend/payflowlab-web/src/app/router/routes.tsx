import { Navigate, type RouteObject } from 'react-router'
import { AppLayout } from '../../components/layout/AppLayout'
import { SimulatePurchasePage } from '../../features/transactions/pages/SimulatePurchasePage'
import { TransactionsPage } from '../../features/transactions/pages/TransactionsPage'
import { NotFoundPage } from '../../pages/NotFoundPage'

export const routes: RouteObject[] = [
  {
    element: <AppLayout />,
    children: [
      { index: true, element: <Navigate to="/transactions" replace /> },
      { path: 'transactions', element: <TransactionsPage /> },
      { path: 'transactions/new', element: <SimulatePurchasePage /> },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
]
