import { AuthProvider } from './context/AuthContext';
import { useAuth } from './context/authStore';
import AuthPage from './pages/AuthPage';
import EventsPage from './pages/EventsPage';
import SeatMapPage from './pages/SeatMapPage';
import MyBookingsPage from './pages/MyBookingsPage';
import { LogOut, Ticket } from 'lucide-react';
import { useState } from 'react';

function MainApp() {
  const { user, logout } = useAuth();
  const [tab, setTab] = useState('events'); // 'events' | 'bookings'
  const [selectedEventId, setSelectedEventId] = useState(null);

  if (!user) return <AuthPage />;

  return (
    <div className="min-h-screen bg-slate-950 text-slate-100">
      <nav className="border-b border-slate-800 bg-slate-900/70 backdrop-blur sticky top-0 z-10">
        <div className="max-w-6xl mx-auto px-4 h-16 flex items-center justify-between">
          <div className="flex items-center gap-6">
            <button
              onClick={() => { setTab('events'); setSelectedEventId(null); }}
              className="flex items-center gap-2 font-bold text-lg cursor-pointer"
            >
              <Ticket className="w-5 h-5 text-indigo-400" /> BookMySlot
            </button>
            <div className="flex gap-2">
              <button
                onClick={() => { setTab('events'); setSelectedEventId(null); }}
                className={`px-3 py-1.5 rounded-lg text-sm cursor-pointer ${
                  tab === 'events' ? 'bg-slate-800 text-white' : 'text-slate-400 hover:text-white'
                }`}
              >
                Events
              </button>
              <button
                onClick={() => { setTab('bookings'); setSelectedEventId(null); }}
                className={`px-3 py-1.5 rounded-lg text-sm cursor-pointer ${
                  tab === 'bookings' ? 'bg-slate-800 text-white' : 'text-slate-400 hover:text-white'
                }`}
              >
                My Bookings
              </button>
            </div>
          </div>

          <div className="flex items-center gap-3">
            <span className="text-xs px-2.5 py-1 rounded-full bg-slate-800 text-slate-300">
              {user.fullName} ({user.role})
            </span>
            <button
              onClick={logout}
              className="p-2 rounded-lg text-slate-400 hover:text-rose-400 hover:bg-slate-800 cursor-pointer"
              title="Logout"
            >
              <LogOut className="w-4 h-4" />
            </button>
          </div>
        </div>
      </nav>

      <main className="max-w-6xl mx-auto px-4 py-8">
        {tab === 'bookings' ? (
          <MyBookingsPage />
        ) : selectedEventId ? (
          <SeatMapPage eventId={selectedEventId} onBack={() => setSelectedEventId(null)} />
        ) : (
          <EventsPage onSelectEvent={(id) => setSelectedEventId(id)} />
        )}
      </main>
    </div>
  );
}

export default function App() {
  return (
    <AuthProvider>
      <MainApp />
    </AuthProvider>
  );
}