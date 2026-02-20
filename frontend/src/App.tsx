import { BrowserRouter, Routes, Route, NavLink } from 'react-router-dom';
import { createContext, useContext, useEffect, useState } from 'react';
import { getCurrentUser, type CurrentUser } from './lib/api';
import Dashboard from './pages/Dashboard';
import WorkoutDetail from './pages/WorkoutDetail';
import Import from './pages/Import';
import Settings from './pages/Settings';
import Metrics from './pages/Metrics';

// --- User context ---
interface UserContextValue {
  user: CurrentUser | null;
  loading: boolean;
  refresh: () => void;
}

export const UserContext = createContext<UserContextValue>({ user: null, loading: true, refresh: () => {} });
export const useUser = () => useContext(UserContext);

// --- Nav ---
const navItems = [
  { to: '/', label: 'Dashboard' },
  { to: '/import', label: 'Import' },
  { to: '/settings', label: 'Settings' },
  { to: '/metrics', label: 'Metrics' },
];

export default function App() {
  const [user, setUser] = useState<CurrentUser | null>(null);
  const [loading, setLoading] = useState(true);

  const fetchUser = () => {
    setLoading(true);
    getCurrentUser()
      .then(setUser)
      .finally(() => setLoading(false));
  };

  useEffect(() => {
    fetchUser();
  }, []);

  return (
    <UserContext.Provider value={{ user, loading, refresh: fetchUser }}>
      <BrowserRouter>
        <div className="min-h-screen bg-gray-900 text-gray-100">
          <nav className="border-b border-gray-700 bg-gray-800">
            <div className="max-w-4xl mx-auto px-4 flex items-center h-14 gap-6">
              <span className="font-bold text-white text-lg mr-4">FitnessApp</span>
              {navItems.map(item => (
                <NavLink
                  key={item.to}
                  to={item.to}
                  end={item.to === '/'}
                  className={({ isActive }) =>
                    `text-sm font-medium transition-colors ${
                      isActive ? 'text-blue-400' : 'text-gray-400 hover:text-gray-200'
                    }`
                  }
                >
                  {item.label}
                </NavLink>
              ))}
              {user && (
                <span className="ml-auto text-sm text-gray-400">{user.displayName}</span>
              )}
            </div>
          </nav>

          <Routes>
            <Route path="/" element={<Dashboard />} />
            <Route path="/workouts/:id" element={<WorkoutDetail />} />
            <Route path="/import" element={<Import />} />
            <Route path="/settings" element={<Settings />} />
            <Route path="/metrics" element={<Metrics />} />
          </Routes>
        </div>
      </BrowserRouter>
    </UserContext.Provider>
  );
}
